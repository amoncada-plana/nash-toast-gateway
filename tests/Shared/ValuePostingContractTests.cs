using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>
/// Posting behavior every player-system adapter must share (D-18 §11): posted, duplicate with the same id, lookup found and
/// not found, and failures as results. Linked into each adapter's tests.
/// </summary>
public abstract class ValuePostingContractTests
{
    protected const string CompsAccountKey = "17";

    protected static PropertySettings Property { get; } = new()
    {
        Id = "nash",
        PlayerSystem = "ANY",
        KeyedAccountNumberAllowed = false,
        PointsAccountType = "1",
        CompsAccountType = "2",
        DebitTransactionType = "5",
        PointsEligibleTag = "Points eligible",
        CompsEligibleTag = "Comp eligible",
        BalanceDisplayTemplate = "{Comp}",
    };

    /// <summary>The player the system knows.</summary>
    protected abstract PlayerRef KnownPlayer { get; }

    /// <summary>A system that posts and looks up.</summary>
    protected abstract IValuePosting Working();

    /// <summary>A system that does not answer.</summary>
    protected abstract IValuePosting Unavailable();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PostingRequest Request(string key = "D0000000000000000A1") => new()
    {
        Player = KnownPlayer,
        AccountKey = CompsAccountKey,
        IdempotencyKey = key,
        Amount = PostingAmount.Of(Money.FromDollars(12.34m)),
        Comment = "Toast check 1042",
    };

    [Fact]
    public async Task Debit_IsPosted_WithATransactionId()
    {
        var result = await Working().DebitAsync(Request(), Property, Token);

        Assert.True(result.IsSuccess);
        Assert.False(string.IsNullOrEmpty(result.Value.TransactionId));
        Assert.False(result.Value.IsDuplicate);
    }

    [Fact]
    public async Task SameKeyAgain_IsADuplicate_OfTheSamePosting()
    {
        var system = Working();
        var first = await system.DebitAsync(Request(), Property, Token);

        var again = await system.DebitAsync(Request(), Property, Token);

        Assert.True(again.Value.IsDuplicate);
        Assert.Equal(first.Value.TransactionId, again.Value.TransactionId);
    }

    [Fact]
    public async Task Lookup_FindsAPosting_ByItsKey()
    {
        var system = Working();
        var posted = await system.DebitAsync(Request(), Property, Token);

        var found = await system.FindPostingAsync(PostingReference.For(Request()), Property, Token);

        Assert.Equal(posted.Value.TransactionId, found.Value.Posting?.TransactionId);
    }

    [Fact]
    public async Task Lookup_OfAKeyNeverPosted_ConfirmsNothingWasPosted()
    {
        var found = await Working().FindPostingAsync(PostingReference.For(Request("D0000000000000000Z9")), Property, Token);

        Assert.False(found.Value.WasPosted);
    }

    [Fact]
    public async Task SystemDown_IsAResult_NeverAConfirmation()
    {
        var system = Unavailable();

        var debit = await system.DebitAsync(Request(), Property, Token);
        var lookup = await system.FindPostingAsync(PostingReference.For(Request()), Property, Token);

        Assert.Contains(debit.Error, (Error[])[PostingErrors.OutcomeUnknown, PostingErrors.NotSent]);
        Assert.Equal(PlayerErrors.SystemUnavailable, lookup.Error);
    }
}
