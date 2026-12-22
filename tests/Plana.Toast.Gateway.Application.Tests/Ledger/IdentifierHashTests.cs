using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Application.Tests.Ledger;

public sealed class IdentifierHashTests
{
    [Fact]
    public void ComparesTheBytes_NotTheMemoryReference()
    {
        var a = new IdentifierHash("1", new byte[] { 1, 2, 3 });
        var b = new IdentifierHash("1", new byte[] { 1, 2, 3 });

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, b with { KeyId = "2" });
        Assert.NotEqual(a, b with { Value = new byte[] { 1, 2, 4 } });
    }
}
