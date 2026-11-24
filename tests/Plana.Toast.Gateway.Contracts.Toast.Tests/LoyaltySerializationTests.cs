using System.Text.Json;

using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Contracts.Toast.Tests;

/// <summary>Field names follow toast-integrations-loyalty-api.yaml 1.1.0 exactly.</summary>
public sealed class LoyaltySerializationTests
{
    [Fact]
    public void InquireRequest_Deserializes()
    {
        const string json = """
            {
              "toastTransactionType": "LOYALTY_INQUIRE",
              "checkTransactionInformation": {
                "loyaltyIdentifier": "tok_abc",
                "orderGuid": "6f1c2a3e-1111-4c2b-9a7d-0a1b2c3d4e5f",
                "check": { "guid": "c-1", "entityType": "Check", "displayNumber": "7", "totalAmount": 10.00 },
                "redemptions": []
              }
            }
            """;

        var request = JsonSerializer.Deserialize(json, LoyaltyJsonContext.Default.LoyaltyTransaction)!;

        Assert.Equal(LoyaltyTransactionType.LoyaltyInquire, request.ToastTransactionType);
        Assert.Equal("tok_abc", request.CheckTransactionInformation?.LoyaltyIdentifier);
        Assert.Equal("7", request.CheckTransactionInformation?.Check?.DisplayNumber);
    }

    [Fact]
    public void InquireResponse_WritesMaxRedemptionsZero()
    {
        var response = new LoyaltyTransactionResponse
        {
            TransactionStatus = LoyaltyTransactionStatus.Accept,
            CheckResponse = new ResponseCheck
            {
                AccountInfo = new AccountInfo { Identifier = "tok_abc", FirstName = "Pat", PointsBalance = "1,250" },
                RedemptionLimit = new RedemptionLimit { MaxRedemptions = 0 },
            },
        };

        var json = JsonSerializer.Serialize(response, LoyaltyJsonContext.Default.LoyaltyTransactionResponse);

        Assert.Equal(
            """{"transactionStatus":"ACCEPT","checkResponse":{"accountInfo":{"identifier":"tok_abc","firstName":"Pat","pointsBalance":"1,250"},"redemptionLimit":{"maxRedemptions":0}}}""",
            json);
    }

    [Fact]
    public void RedemptionLimit_WritesExplicitNull()
    {
        // T-23: null = unlimited and must be written; absent would mean "no restriction".
        var json = JsonSerializer.Serialize(
            new LoyaltyTransactionResponse
            {
                TransactionStatus = LoyaltyTransactionStatus.Accept,
                CheckResponse = new ResponseCheck { RedemptionLimit = new RedemptionLimit() },
            },
            LoyaltyJsonContext.Default.LoyaltyTransactionResponse);

        Assert.Contains("\"redemptionLimit\":{\"maxRedemptions\":null}", json, StringComparison.Ordinal);
    }

    [Fact]
    public void ErrorResponse_HasOnlyStatus()
    {
        var json = JsonSerializer.Serialize(
            new LoyaltyTransactionResponse { TransactionStatus = LoyaltyTransactionStatus.ErrorInvalidToastTransactionType },
            LoyaltyJsonContext.Default.LoyaltyTransactionResponse);

        Assert.Equal("""{"transactionStatus":"ERROR_INVALID_TOAST_TRANSACTION_TYPE"}""", json);
    }
}
