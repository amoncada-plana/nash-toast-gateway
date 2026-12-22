using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Application.Tests.Ledger;

public sealed class LedgerStatusRulesTests
{
    [Theory]
    [InlineData(LedgerEntryStatus.Pending, true)]
    [InlineData(LedgerEntryStatus.Rejected, true)]
    [InlineData(LedgerEntryStatus.Posted, false)]
    [InlineData(LedgerEntryStatus.Failed, false)]
    [InlineData(LedgerEntryStatus.Reversed, false)]
    public void InitialStatus(LedgerEntryStatus status, bool valid) => Assert.Equal(valid, LedgerStatusRules.IsValidInitial(status));

    [Fact]
    public void OnlyTheseChangesAreAllowed()
    {
        var allowed = new HashSet<(LedgerEntryType, LedgerEntryStatus, LedgerEntryStatus)>
        {
            (LedgerEntryType.Debit, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted),
            (LedgerEntryType.Debit, LedgerEntryStatus.Pending, LedgerEntryStatus.Failed),
            (LedgerEntryType.Debit, LedgerEntryStatus.Posted, LedgerEntryStatus.Reversed),
            (LedgerEntryType.Credit, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted),
            (LedgerEntryType.Credit, LedgerEntryStatus.Pending, LedgerEntryStatus.Failed),
        };

        foreach (var type in Enum.GetValues<LedgerEntryType>())
        {
            foreach (var from in Enum.GetValues<LedgerEntryStatus>())
            {
                foreach (var to in Enum.GetValues<LedgerEntryStatus>())
                {
                    Assert.True(
                        allowed.Contains((type, from, to)) == LedgerStatusRules.CanChange(type, from, to),
                        $"{type}: {from} -> {to}");
                }
            }
        }
    }
}
