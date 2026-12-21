using System.Text.Json;

using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Contracts.Toast.Tests;

/// <summary>Types added for UC-01. Field names follow toast-integrations-loyalty-api.yaml 1.1.0 exactly.</summary>
public sealed class LoyaltyTransactionTypesSerializationTests
{
    [Fact]
    public void SearchRequest_Deserializes()
    {
        var criteria = Read("""
            {"toastTransactionType":"LOYALTY_SEARCH","searchTransactionInformation":{"searchCriteria":
            {"firstName":"Pat","lastName":"Sample","email":"pat@example.test","phone":"6035550100"}}}
            """).SearchTransactionInformation?.SearchCriteria;

        Assert.Equal(("Pat", "Sample", "pat@example.test", "6035550100"), (criteria?.FirstName, criteria?.LastName, criteria?.Email, criteria?.Phone));
    }

    [Fact]
    public void CheckRequest_ReadsItemsAndDiscounts_AndAcceptsUnknownValues()
    {
        var check = Read("""
            {"toastTransactionType":"LOYALTY_INQUIRE","checkTransactionInformation":{"loyaltyIdentifier":"tok","check":{"guid":"c","voided":false,
            "selections":[{"guid":"s","item":{"guid":"i","multiLocationId":"ml"},"itemGroup":{"guid":"g"},"quantity":2,"selectionType":"SOMETHING_NEW",
            "deferred":false,"preDiscountPrice":20.00,"price":15.00,"tax":1.2,"taxInclusion":"NOT_INCLUDED","voided":false,"appliedDiscounts":[],
            "modifiers":[{"item":{"guid":"m"},"price":1.5}]}],
            "appliedDiscounts":[{"guid":"d","name":"Points","discountAmount":5.00,"processingState":"PENDING_APPLIED",
            "loyaltyDetails":{"vendor":"INTEGRATION","referenceId":"offer-1"}}]}}}
            """).CheckTransactionInformation!.Check!;

        var selection = Assert.Single(check.Selections!);
        Assert.Equal(("i", "ml", "g"), (selection.Item?.Guid, selection.Item?.MultiLocationId, selection.ItemGroup?.Guid));
        Assert.Equal((2m, 20m, 15m, 1.2m), (selection.Quantity, selection.PreDiscountPrice, selection.Price, selection.Tax));
        Assert.Equal("SOMETHING_NEW", selection.SelectionType);
        Assert.Equal("m", Assert.Single(selection.Modifiers!).Item?.Guid);
        var discount = Assert.Single(check.AppliedDiscounts!);
        Assert.Equal(("d", 5m, "PENDING_APPLIED", "offer-1"),
            (discount.Guid, discount.DiscountAmount, discount.ProcessingState, discount.LoyaltyDetails?.ReferenceId));
    }

    [Fact]
    public void ReverseRequest_Deserializes()
    {
        var reverse = Read("""
            {"toastTransactionType":"LOYALTY_REVERSE","reverseTransactionInformation":{"loyaltyIdentifier":"tok","transactionId":"t-1",
            "redemptions":[{"identifier":"o-1","selectionGuid":"s","appliedDiscountGuid":"d","multiItemDiscountGuid":"m","amount":1.5,"quantity":1,
            "name":"n","itemApplication":[{"selectionIdentifier":"s","amount":1.5,"appliedDiscountIdentifier":"d"}]}]}}
            """).ReverseTransactionInformation;

        Assert.Equal("t-1", reverse?.TransactionId);
        var redemption = Assert.Single(reverse!.Redemptions!);
        Assert.Equal(1.5m, redemption.Amount);
        Assert.Equal("d", Assert.Single(redemption.ItemApplication!).AppliedDiscountIdentifier);
    }

    [Fact]
    public void SignupAndTransferRequests_Deserialize()
    {
        Assert.Equal("6035550100", Read("""{"signupTransactionInformation":{"phone":"6035550100"}}""").SignupTransactionInformation?.Phone);
        var transfer = Read("""{"transferTransactionInformation":{"fromLoyaltyIdentifier":"a","toLoyaltyIdentifier":"b"}}""").TransferTransactionInformation;
        Assert.Equal(("a", "b"), (transfer?.FromLoyaltyIdentifier, transfer?.ToLoyaltyIdentifier));
    }

    [Fact]
    public void Responses_UseSpecNames()
    {
        Assert.Equal(
            """{"transactionStatus":"ACCEPT","searchResponse":{"accounts":[{"identifier":"tok","firstName":"Pat"}]}}""",
            Write(new LoyaltyTransactionResponse
            {
                TransactionStatus = LoyaltyTransactionStatus.Accept,
                SearchResponse = new ResponseSearch { Accounts = [new AccountInfo { Identifier = "tok", FirstName = "Pat" }] },
            }));

        Assert.Equal(
            """{"transactionStatus":"ACCEPT","checkResponse":{"offers":[{"identifier":"o","name":"n","applicable":true,"selectionType":"CHECK","amount":5}],"rejectedRedemptions":[{"redemption":{"identifier":"r","appliedDiscountGuid":"d"},"message":"m"}],"appliedRedemptions":[],"userMessage":"u"}}""",
            Write(new LoyaltyTransactionResponse
            {
                TransactionStatus = LoyaltyTransactionStatus.Accept,
                CheckResponse = new ResponseCheck
                {
                    Offers = [new Offer { Identifier = "o", Name = "n", Applicable = true, SelectionType = OfferSelectionType.Check, Amount = 5m }],
                    RejectedRedemptions = [new RejectedRedemption { Redemption = new Redemption { Identifier = "r", AppliedDiscountGuid = "d" }, Message = "m" }],
                    AppliedRedemptions = [],
                    UserMessage = "u",
                },
            }));
    }

    [Fact]
    public void ToString_NeverRevealsSensitiveData()
    {
        const string secret = "SECRET-VALUE";
        object[] values =
        [
            new AccountInfo { FirstName = secret, Identifier = secret },
            new AccountSearchCriteria { LastName = secret, Phone = secret },
            new LoyaltyTransaction
            {
                CheckTransactionInformation = new TransactionInformationCheck { LoyaltyIdentifier = secret },
                SearchTransactionInformation = new TransactionInformationSearch { SearchCriteria = new AccountSearchCriteria { Email = secret } },
                SignupTransactionInformation = new TransactionInformationSignup { Email = secret },
                ReverseTransactionInformation = new TransactionInformationReverse { LoyaltyIdentifier = secret },
                TransferTransactionInformation = new TransactionInformationTransfer { ToLoyaltyIdentifier = secret },
            },
        ];

        Assert.All(values, v => Assert.DoesNotContain(secret, v.ToString(), StringComparison.Ordinal));
    }

    private static LoyaltyTransaction Read(string json) => JsonSerializer.Deserialize(json, LoyaltyJsonContext.Default.LoyaltyTransaction)!;

    private static string Write(LoyaltyTransactionResponse response) =>
        JsonSerializer.Serialize(response, LoyaltyJsonContext.Default.LoyaltyTransactionResponse);
}
