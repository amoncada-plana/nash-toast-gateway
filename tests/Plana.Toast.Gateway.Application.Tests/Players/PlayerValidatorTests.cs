using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Players;

/// <summary>The player validation table of UC-01.</summary>
public sealed class PlayerValidatorTests
{
    private static readonly PlayerSnapshot Good = InMemoryPlayerLookup.Player() with { Card = InMemoryPlayerLookup.GoodCard };
    private static readonly PlayerCardStatus Card = InMemoryPlayerLookup.GoodCard;
    private static readonly PlayerAccountBalance Account = new(10m, IsFrozen: false, IsPinProtected: false);

    public static TheoryData<string, PlayerSnapshot, Error> Rejections => new()
    {
        { "barred", Good with { IsBarred = true }, PlayerErrors.Barred },
        { "inactive", Good with { IsActive = false }, PlayerErrors.Inactive },
        { "card lost", Good with { Card = Card with { IsLost = true } }, PlayerErrors.CardLost },
        { "card inactive", Good with { Card = Card with { IsActive = false } }, PlayerErrors.CardInactive },
        { "card expired", Good with { Card = Card with { IsExpired = true } }, PlayerErrors.CardExpired },
        { "PIN on profile", Good with { IsPinProtected = true }, PlayerErrors.PinProtected },
        { "PIN on card", Good with { Card = Card with { IsPinProtected = true } }, PlayerErrors.PinProtected },
        { "PIN on points", Good with { Points = Account with { IsPinProtected = true } }, PlayerErrors.PinProtected },
        { "PIN on comps", Good with { Comps = Account with { IsPinProtected = true } }, PlayerErrors.PinProtected },
        { "points frozen", Good with { Points = Account with { IsFrozen = true } }, PlayerErrors.AccountFrozen },
        { "comps frozen", Good with { Comps = Account with { IsFrozen = true } }, PlayerErrors.AccountFrozen },
    };

    [Theory]
    [MemberData(nameof(Rejections), DisableDiscoveryEnumeration = true)]
    public void Rejects(string reason, PlayerSnapshot player, Error expected)
    {
        Assert.NotEmpty(reason);
        Assert.Equal(expected, PlayerValidator.FindRejection(player));
    }

    [Fact]
    public void Accepts_GoodPlayer_WithAndWithoutCard()
    {
        Assert.Null(PlayerValidator.FindRejection(Good));
        Assert.Null(PlayerValidator.FindRejection(Good with { Card = null, Points = null, Comps = null }));
    }
}
