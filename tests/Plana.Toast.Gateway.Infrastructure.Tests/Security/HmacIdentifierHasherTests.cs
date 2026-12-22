using System.Text;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Infrastructure.Security;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Security;

public sealed class HmacIdentifierHasherTests
{
    private const string Card = "6001234567";
    private static readonly string Key1 = Convert.ToBase64String([.. Enumerable.Repeat((byte)1, 32)]);
    private static readonly string Key2 = Convert.ToBase64String([.. Enumerable.Repeat((byte)2, 32)]);

    [Fact]
    public void SameIdentifier_Matches_AlsoAfterARestart()
    {
        var hash = Create("1", ("1", Key1)).Hash(Card);

        Assert.Equal("1", hash.KeyId);
        Assert.Equal(32, hash.Value.Length);
        Assert.True(Create("1", ("1", Key1)).Matches(Card, hash));
        Assert.False(Create("1", ("1", Key1)).Matches("6001234568", hash));
    }

    [Fact]
    public void DoesNotContainTheIdentifier() =>
        Assert.DoesNotContain(Card, Encoding.UTF8.GetString(Create("1", ("1", Key1)).Hash(Card).Value.Span), StringComparison.Ordinal);

    [Fact]
    public void IsNotThePlainSha256_NorTheTokenKey()
    {
        // A plain hash of a card number could be reversed by trying every number; the key prevents that.
        var hash = Create("1", ("1", Key1)).Hash(Card).Value.ToArray();

        Assert.NotEqual(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Card)), hash);
        Assert.NotEqual(System.Security.Cryptography.HMACSHA256.HashData(Convert.FromBase64String(Key1), Encoding.UTF8.GetBytes(Card)), hash);
    }

    [Fact]
    public void AfterRotation_OldHashesStillMatch_UntilTheOldKeyIsRemoved()
    {
        var old = Create("1", ("1", Key1)).Hash(Card);
        var rotated = Create("2", ("1", Key1), ("2", Key2));

        Assert.True(rotated.Matches(Card, old));
        Assert.Equal("2", rotated.Hash(Card).KeyId);
        Assert.False(Create("2", ("2", Key2)).Matches(Card, old));
    }

    private static HmacIdentifierHasher Create(string current, params (string Id, string Key)[] keys)
    {
        var options = new PlayerTokenOptions { CurrentKeyId = current };
        foreach (var (id, key) in keys)
        {
            options.Keys[id] = new PlayerTokenKey { Key = key };
        }

        return new HmacIdentifierHasher(Options.Create(options));
    }
}
