using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Infrastructure.Persistence;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Persistence;

/// <summary>Checks that need no database.</summary>
public sealed class GatewayModelTests
{
    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var db = new GatewayDesignTimeDbContextFactory().CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges(), "Run 'dotnet ef migrations add' (see CLAUDE.md).");
    }

    [Theory]
    [InlineData(LedgerEntryOrigin.SafetyNet, "SAFETY_NET")]
    [InlineData(LedgerEntryOrigin.Toast, "TOAST")]
    [InlineData(LedgerEntryStatus.Pending, "PENDING")]
    public void EnumText_IsUpperSnake(Enum value, string text) => Assert.Equal(text, value switch
    {
        LedgerEntryOrigin o => LedgerNames.Text(o),
        LedgerEntryStatus s => LedgerNames.Text(s),
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    });

    [Fact]
    public void EveryEnumValue_IsAllowedByItsCheckConstraint_AndReadsBack()
    {
        using var db = new GatewayDesignTimeDbContextFactory().CreateDbContext([]);
        var checks = db.GetService<IDesignTimeModel>().Model.GetEntityTypes().SelectMany(e => e.GetCheckConstraints()).Select(c => c.Sql).ToList();

        AssertAll<LedgerEntryType>(checks);
        AssertAll<LedgerValueKind>(checks);
        AssertAll<LedgerEntryOrigin>(checks);
        AssertAll<LedgerEntryStatus>(checks);
        AssertAll<ToastTransactionStatus>(checks);
    }

    private static void AssertAll<TEnum>(List<string> checks)
        where TEnum : struct, Enum
    {
        foreach (var value in Enum.GetValues<TEnum>())
        {
            var text = LedgerNames.Text(value);
            Assert.Contains(checks, c => c.Contains($"'{text}'", StringComparison.Ordinal));
            Assert.Equal(value, LedgerNames.Parse<TEnum>(text));
        }
    }
}
