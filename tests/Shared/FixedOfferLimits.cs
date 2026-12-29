using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>Limits set by the test; none by default. Linked into the test projects that need it.</summary>
internal sealed class FixedOfferLimits : IOfferLimitSource
{
    public Result<OfferLimits> Points { get; set; } = Result<OfferLimits>.Success(OfferLimits.None);

    public Result<OfferLimits> Comps { get; set; } = Result<OfferLimits>.Success(OfferLimits.None);

    public Task<Result<OfferLimits>> GetAsync(
        IdentifiedPlayer player, PropertySettings property, PlayerAccountKind kind, CancellationToken cancellationToken) =>
        Task.FromResult(kind == PlayerAccountKind.Points ? Points : Comps);
}
