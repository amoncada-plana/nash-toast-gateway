using System.Text.Json;

using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Contracts.Toast.Tender;

namespace Plana.Toast.Gateway.Contracts.Toast.Tests;

/// <summary>Wire names must match the pinned specs exactly (spec-traceability T-06, T-07, T-09, T-10, T-17).</summary>
public sealed class EnumWireNameTests
{
    // Copied from toast-tender-api.yaml 0.1.0 and toast-integrations-loyalty-api.yaml 1.1.0.
    private static readonly string[] TenderTypes =
        ["TENDER_SEARCH", "TENDER_SEARCH_CONFIG", "TENDER_RETRIEVE_DISCOUNTS", "TENDER_RETRIEVE_PAYMENTS", "TENDER_REDEEM", "TENDER_GRATUITY", "TENDER_REVERSE"];

    private static readonly string[] TenderStatuses =
    [
        "ACCEPT", "ERROR", "ERROR_INVALID_TOAST_TRANSACTION_TYPE", "ERROR_INVALID_INPUT_PROPERTIES", "ERROR_INVALID_TOKEN",
        "ERROR_INVALID_RESTAURANT", "ERROR_TRANSACTION_DOES_NOT_EXIST", "ERROR_TRANSACTION_CANNOT_BE_REVERSED", "ERROR_ACCOUNT_INVALID",
        "ERROR_ACCOUNT_NO_POST", "ERROR_CHECKED_OUT", "ERROR_FOLIO_IN_USE", "ERROR_INSUFFICIENT_FUNDS", "ERROR_NETWORK",
        "ERROR_UNABLE_TO_PROCESS", "ERROR_UNABLE_TO_PROCESS_REASON", "ERROR_UNMAPPED_SPECIFIC_ITEMIZER",
    ];

    private static readonly string[] TenderPaymentTypes = ["CREDIT", "STORED_VALUE", "REWARD", "OTHER", "UNDETERMINED"];

    private static readonly string[] TenderPropertyTypes =
        ["FOLIO", "GUEST_NAME", "GUEST_SURNAME", "RESULT_NUMBER", "REWARDS_LEVEL", "ROOM_ID", "OTHER"];

    private static readonly string[] LoyaltyTypes =
        ["LOYALTY_INQUIRE", "LOYALTY_SEARCH", "LOYALTY_SIGNUP", "LOYALTY_REDEEM", "LOYALTY_ACCRUE", "LOYALTY_REVERSE", "LOYALTY_TRANSFER"];

    private static readonly string[] LoyaltyStatuses =
    [
        "ACCEPT", "ERROR_INVALID_TOAST_TRANSACTION_TYPE", "ERROR_ACCOUNT_INVALID", "ERROR_INVALID_INPUT_PROPERTIES",
        "ERROR_TRANSACTION_DOES_NOT_EXIST", "ERROR_INVALID_TOKEN", "ERROR_TRANSACTION_CANNOT_BE_REVERSED", "ERROR_INVALID_RESTAURANT",
        "ERROR_INVALID_TRANSFER", "ERROR_ALREADY_REGISTERED",
    ];

    [Fact]
    public void TenderTransactionType_MatchesSpec() => AssertWireNames<TenderTransactionType>(TenderTypes);

    [Fact]
    public void TenderTransactionStatus_MatchesSpec() => AssertWireNames<TenderTransactionStatus>(TenderStatuses);

    [Fact]
    public void TenderPaymentType_MatchesSpec() => AssertWireNames<TenderPaymentType>(TenderPaymentTypes);

    [Fact]
    public void TenderPropertyType_MatchesSpec() => AssertWireNames<TenderPropertyType>(TenderPropertyTypes);

    [Fact]
    public void LoyaltyTransactionType_MatchesSpec() => AssertWireNames<LoyaltyTransactionType>(LoyaltyTypes);

    [Fact]
    public void LoyaltyTransactionStatus_MatchesSpec() => AssertWireNames<LoyaltyTransactionStatus>(LoyaltyStatuses);

    [Fact]
    public void LoyaltyStatuses_DoNotInclude_TenderOnlyCodes()
    {
        // D-22: loyalty has no ERROR_UNABLE_TO_PROCESS* or ERROR_INSUFFICIENT_FUNDS.
        Assert.DoesNotContain(LoyaltyStatuses, s => s.StartsWith("ERROR_UNABLE_TO_PROCESS", StringComparison.Ordinal));
        Assert.DoesNotContain("ERROR_INSUFFICIENT_FUNDS", LoyaltyStatuses);
        Assert.False(ToastWireNames.TryParse<LoyaltyTransactionStatus>("ERROR_INSUFFICIENT_FUNDS", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tender_redeem")]
    [InlineData("TENDER_REDEEM ")]
    [InlineData("LOYALTY_INQUIRE")]
    [InlineData("TENDER_UNKNOWN")]
    public void TryParse_RejectsUnknownOrNonExactValues(string? header)
    {
        Assert.False(ToastWireNames.TryParse<TenderTransactionType>(header, out _));
    }

    [Fact]
    public void TryParse_AcceptsExactHeaderValue()
    {
        Assert.True(ToastWireNames.TryParse<TenderTransactionType>("TENDER_REDEEM", out var type));
        Assert.Equal(TenderTransactionType.TenderRedeem, type);
    }

    private static void AssertWireNames<TEnum>(string[] expected)
        where TEnum : struct, Enum
    {
        var values = Enum.GetValues<TEnum>();
        var wire = values.Select(ToastWireNames.ToWireName).ToArray();

        Assert.Equal(expected, wire);

        foreach (var value in values)
        {
            var name = ToastWireNames.ToWireName(value);
            Assert.True(ToastWireNames.TryParse<TEnum>(name, out var parsed));
            Assert.Equal(value, parsed);
#pragma warning disable IL2026, IL3050 // Test only: reflection-based serializer is fine here.
            Assert.Equal($"\"{name}\"", JsonSerializer.Serialize(value));
#pragma warning restore IL2026, IL3050
        }
    }
}
