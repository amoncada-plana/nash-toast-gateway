using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Application.Tests.Ledger;

public sealed class PostingIdsTests
{
    [Fact]
    public void NewDebit_FitsTheNConnectLimit_AndHasTheDebitForm()
    {
        var key = PostingIds.NewDebit();

        Assert.Equal(19, key.Length);
        Assert.True(key.Length <= 20); // nConnect ExternalTransactionId maximum
        Assert.True(PostingIds.IsDebit(key));
        Assert.False(PostingIds.IsCredit(key));
        Assert.DoesNotContain(key[1..], c => c is 'I' or 'L' or 'O' or 'U');
    }

    [Fact]
    public void NewDebit_IsUnique() =>
        Assert.Equal(10_000, Enumerable.Range(0, 10_000).Select(_ => PostingIds.NewDebit()).Distinct().Count());

    [Fact]
    public void CreditFor_KeepsTheRandomPart_SoTheSameDebitAlwaysGetsTheSameCredit()
    {
        var debit = PostingIds.NewDebit();

        var credit = PostingIds.CreditFor(debit);

        Assert.True(PostingIds.IsCredit(credit));
        Assert.Equal('C', credit[0]);
        Assert.Equal(debit[1..], credit[1..]);
        Assert.Equal(credit, PostingIds.CreditFor(debit));
    }

    [Theory]
    [InlineData("C0123456789ABCDEFGH")] // a credit
    [InlineData("D0123456789ABCDEFG")] // too short
    [InlineData("D0123456789ABCDEFGHJ")] // too long
    [InlineData("D0123456789ABCDEFGI")] // I is not in the alphabet
    [InlineData("d0123456789abcdefgh")] // lower case
    public void CreditFor_RefusesWhatIsNotADebitKey(string value) =>
        Assert.Throws<ArgumentException>(() => PostingIds.CreditFor(value));

    [Fact]
    public void NullIsNeither()
    {
        Assert.False(PostingIds.IsDebit(null));
        Assert.False(PostingIds.IsCredit(null));
    }
}
