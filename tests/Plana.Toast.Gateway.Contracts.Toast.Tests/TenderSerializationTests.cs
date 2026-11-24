using System.Text.Json;

using Plana.Toast.Gateway.Contracts.Toast.Tender;

namespace Plana.Toast.Gateway.Contracts.Toast.Tests;

/// <summary>Field names follow toast-tender-api.yaml 0.1.0 exactly.</summary>
public sealed class TenderSerializationTests
{
    [Fact]
    public void RedeemRequest_Deserializes_SpecFieldNames_AndIgnoresUnknownMembers()
    {
        const string json = """
            {
              "redeemTransactionInformation": {
                "tenderIdentifier": "tok_abc",
                "orderGuid": "6f1c2a3e-1111-4c2b-9a7d-0a1b2c3d4e5f",
                "check": { "guid": "c-1", "entityType": "Check", "displayNumber": "42", "amount": 18.50, "totalAmount": 20.03, "selections": [] },
                "tenderPaymentsApplied": [
                  { "name": "Player Points", "identifier": "p-1", "type": "OTHER", "amount": 20.03, "tipAmount": 0,
                    "paymentGuid": "0b7e5c1a-2222-4d3e-8f9a-1b2c3d4e5f60" }
                ],
                "revenueCenter": { "guid": "9a8b7c6d-3333-4e5f-a1b2-c3d4e5f60718", "name": "Bar" },
                "someFutureField": true
              }
            }
            """;

        var request = JsonSerializer.Deserialize(json, TenderJsonContext.Default.TenderTransaction);

        var redeem = Assert.IsType<TransactionInformationRedeem>(request?.RedeemTransactionInformation);
        Assert.Equal("tok_abc", redeem.TenderIdentifier);
        Assert.Equal(Guid.Parse("6f1c2a3e-1111-4c2b-9a7d-0a1b2c3d4e5f"), redeem.OrderGuid);
        Assert.Equal("42", redeem.Check?.DisplayNumber);
        Assert.Equal(20.03m, redeem.Check?.TotalAmount);
        var payment = Assert.Single(redeem.TenderPaymentsApplied!);
        Assert.Equal(TenderPaymentType.Other, payment.Type);
        Assert.Equal(20.03m, payment.Amount);
        Assert.Equal("Bar", redeem.RevenueCenter?.Name);
        Assert.Null(request!.SearchTransactionInformation);
    }

    [Fact]
    public void SearchRequest_Deserializes()
    {
        const string json = """
            { "searchTransactionInformation": { "searchTerms": [ { "key": "lastName", "value": "Smith" } ],
              "checkGuid": "0b7e5c1a-2222-4d3e-8f9a-1b2c3d4e5f60" } }
            """;

        var search = JsonSerializer.Deserialize(json, TenderJsonContext.Default.TenderTransaction)!.SearchTransactionInformation!;

        var term = Assert.Single(search.SearchTerms!);
        Assert.Equal("lastName", term.Key);
        Assert.Equal("Smith", term.Value);
        Assert.Null(search.SwipeData);
    }

    [Fact]
    public void RetrievePaymentsRequest_Deserializes_Amounts()
    {
        const string json = """{ "paymentsTransactionInformation": { "tenderIdentifier": "tok", "amount": 12.34, "tipAmount": 2.00 } }""";

        var payments = JsonSerializer.Deserialize(json, TenderJsonContext.Default.TenderTransaction)!.PaymentsTransactionInformation!;

        Assert.Equal(12.34m, payments.Amount);
        Assert.Equal(2.00m, payments.TipAmount);
    }

    [Fact]
    public void EmptyRetrieveDiscountsReply_IsAcceptWithEmptyDiscountList()
    {
        var response = new TenderTransactionResponse
        {
            TransactionStatus = TenderTransactionStatus.Accept,
            DiscountsResponse = new TransactionResponseDiscounts { TenderDiscounts = [] },
        };

        var json = JsonSerializer.Serialize(response, TenderJsonContext.Default.TenderTransactionResponse);

        Assert.Equal("""{"transactionStatus":"ACCEPT","discountsResponse":{"tenderDiscounts":[]}}""", json);
    }

    [Fact]
    public void SearchConfigResponse_Serializes_KeyValueFields()
    {
        var response = new TenderTransactionResponse
        {
            TransactionStatus = TenderTransactionStatus.Accept,
            SearchConfigResponse = new TransactionResponseSearchConfig
            {
                SearchTermNames = [new KeyValue { Key = "lastName", Value = "Last name", TenderPropertyType = TenderPropertyType.GuestSurname, MaxLength = 32 }],
            },
        };

        var json = JsonSerializer.Serialize(response, TenderJsonContext.Default.TenderTransactionResponse);

        Assert.Equal(
            """{"transactionStatus":"ACCEPT","searchConfigResponse":{"searchTermNames":[{"key":"lastName","value":"Last name","tenderPropertyType":"GUEST_SURNAME","maxLength":32}]}}""",
            json);
    }

    [Fact]
    public void ErrorResponse_Serializes_ErrorDetails()
    {
        var response = new TenderTransactionResponse
        {
            TransactionStatus = TenderTransactionStatus.ErrorUnableToProcessReason,
            ErrorDetails = new Dictionary<string, string> { ["errorMessage"] = "Available: $12.00" },
        };

        var json = JsonSerializer.Serialize(response, TenderJsonContext.Default.TenderTransactionResponse);

        Assert.Equal("""{"transactionStatus":"ERROR_UNABLE_TO_PROCESS_REASON","errorDetails":{"errorMessage":"Available: $12.00"}}""", json);
    }

    [Fact]
    public void PaymentsResponse_Serializes_TenderPayment()
    {
        var response = new TenderTransactionResponse
        {
            TransactionStatus = TenderTransactionStatus.Accept,
            PaymentsResponse = new TransactionResponsePayments
            {
                TenderPayments = [new TenderPayment { Name = "Player Points", Identifier = "p-1", Amount = 20.03m }],
            },
        };

        var json = JsonSerializer.Serialize(response, TenderJsonContext.Default.TenderTransactionResponse);

        Assert.Equal(
            """{"transactionStatus":"ACCEPT","paymentsResponse":{"tenderPayments":[{"name":"Player Points","identifier":"p-1","amount":20.03}]}}""",
            json);
    }
}
