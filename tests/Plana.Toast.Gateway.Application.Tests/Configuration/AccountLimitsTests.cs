using Plana.Toast.Gateway.Application.Configuration;

namespace Plana.Toast.Gateway.Application.Tests.Configuration;

/// <summary>Rank limits fall back to the property-wide values field by field (D-49).</summary>
public sealed class AccountLimitsTests
{
    private static readonly AccountLimits Limits = new()
    {
        Default = new AccountLimit(PerTransaction: 100m, Daily: 500m),
        ByRank = new Dictionary<string, AccountLimit>(StringComparer.OrdinalIgnoreCase)
        {
            ["Gold"] = new(PerTransaction: null, Daily: 1_000m),
        },
    };

    [Theory]
    [InlineData("Gold", 100, 1_000)]
    [InlineData(" gold ", 100, 1_000)]
    [InlineData("Evergreen", 100, 500)]
    [InlineData(null, 100, 500)]
    public void For_UsesTheRank_ThenTheDefault(string? rank, int perTransaction, int daily) =>
        Assert.Equal(new AccountLimit(perTransaction, daily), Limits.For(rank));

    [Fact]
    public void None_HasNoLimit()
    {
        Assert.True(AccountLimits.None.For("Gold").IsNone);
        Assert.False(Limits.For(null).IsNone);
    }
}
