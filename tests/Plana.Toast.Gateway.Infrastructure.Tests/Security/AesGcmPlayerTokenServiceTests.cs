using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Infrastructure.Security;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Security;

public sealed class AesGcmPlayerTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly string Key1 = Convert.ToBase64String([.. Enumerable.Repeat((byte)1, 32)]);
    private static readonly string Key2 = Convert.ToBase64String([.. Enumerable.Repeat((byte)2, 32)]);
    private static readonly PlayerToken Token = new("nash", new PlayerRef("NCONNECT", "900000601"), PlayerLookupMethod.Card);

    [Fact]
    public void RoundTrips_AndIsStable()
    {
        var service = Create("1", ("1", Key1, null));

        var value = service.Protect(Token);

        Assert.True(service.IsToken(value));
        Assert.Equal(Token, service.Unprotect(value));
        Assert.Equal(value, service.Protect(Token));
        Assert.Equal(value, Create("1", ("1", Key1, null)).Protect(Token)); // also after a restart
    }

    [Fact]
    public void DiffersByPlayerMethodAndProperty()
    {
        var service = Create("1", ("1", Key1, null));
        PlayerToken[] tokens =
        [
            Token,
            Token with { Method = PlayerLookupMethod.Search },
            Token with { PropertyId = "other" },
            Token with { Player = new PlayerRef("NCONNECT", "900000602") },
        ];

        Assert.Equal(tokens.Length, tokens.Select(service.Protect).Distinct().Count());
    }

    [Fact]
    public void DoesNotRevealThePlayer() =>
        Assert.DoesNotContain("900000601", Create("1", ("1", Key1, null)).Protect(Token), StringComparison.Ordinal);

    [Fact]
    public void AlteredToken_IsRejected_WhereverItIsChanged()
    {
        var service = Create("1", ("1", Key1, null));
        var value = service.Protect(Token);

        // The last character is skipped: some of its bits are Base64 padding.
        for (var i = 0; i < value.Length - 1; i++)
        {
            var altered = value.ToCharArray();
            altered[i] = altered[i] == 'A' ? 'B' : 'A';
            Assert.Null(service.Unprotect(new string(altered)));
        }
    }

    [Theory]
    [InlineData("pt.")]
    [InlineData("pt.1.")]
    [InlineData("pt.1.AAAA")]
    [InlineData("pt.1.***")]
    [InlineData("pt.9.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("pt.1.A.B")]
    public void MalformedToken_IsRejected(string value) => Assert.Null(Create("1", ("1", Key1, null)).Unprotect(value));

    [Fact]
    public void ReplacedKey_IsAcceptedOnlyUntilItsDate()
    {
        var old = Create("1", ("1", Key1, null)).Protect(Token);

        Assert.Equal(Token, Create("2", ("1", Key1, Now.AddHours(1)), ("2", Key2, null)).Unprotect(old));
        Assert.Null(Create("2", ("1", Key1, Now), ("2", Key2, null)).Unprotect(old));
        Assert.Null(Create("2", ("2", Key2, null)).Unprotect(old));
    }

    [Theory]
    [InlineData("1", "1", "not base64")]
    [InlineData("1", "1", "AAAA")]
    [InlineData("2", "1", null)]
    [InlineData("bad id", "bad id", null)]
    [InlineData("toolongid", "toolongid", null)]
    public void InvalidKeyRing_StopsTheHost(string current, string id, string? key)
    {
        var ex = Assert.Throws<OptionsValidationException>(() => Create(current, (id, key ?? Key1, Now)));
        Assert.DoesNotContain(Key1, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReplacedKeyWithoutDate_StopsTheHost() =>
        Assert.Throws<OptionsValidationException>(() => Create("2", ("1", Key1, null), ("2", Key2, null)));

    private static IPlayerTokenService Create(string current, params (string Id, string Key, DateTimeOffset? AcceptUntil)[] keys)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FixedClock());
        services.AddPlayerTokens().Configure(o =>
        {
            o.CurrentKeyId = current;
            foreach (var (id, key, until) in keys)
            {
                o.Keys[id] = new PlayerTokenKey { Key = key, AcceptUntil = until };
            }
        });
        return services.BuildServiceProvider().GetRequiredService<IPlayerTokenService>();
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
