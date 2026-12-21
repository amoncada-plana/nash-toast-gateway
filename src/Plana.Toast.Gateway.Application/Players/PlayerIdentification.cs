using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Players;

/// <summary>
/// Resolves a loyalty identifier to an accepted player, in UC-01 order: gateway token, card value, then the keyed
/// number where the property allows it.
/// </summary>
/// <remarks>Toast does not say whether a value was swiped or typed, so digits are always tried as a card first (O-50).</remarks>
public sealed class PlayerIdentification(IPlayerSystemResolver systems, IPlayerTokenService tokens, ICardValueParser cardParser)
{
    /// <summary>Finds and validates the player.</summary>
    public async Task<Result<IdentifiedPlayer>> IdentifyAsync(
        string identifier, PropertySettings property, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        ArgumentNullException.ThrowIfNull(property);

        var lookup = systems.GetLookup(property.PlayerSystem);

        if (tokens.IsToken(identifier))
        {
            // A token works only at the property and player system that issued it.
            if (tokens.Unprotect(identifier) is not { } token
                || token.PropertyId != property.Id || token.Player.PlayerSystem != property.PlayerSystem)
            {
                return Result<IdentifiedPlayer>.Failure(PlayerErrors.InvalidIdentifier);
            }

            var known = await lookup.GetAsync(token.Player, property, cancellationToken).ConfigureAwait(false);
            return Accept(known, token.Method);
        }

        if (!cardParser.TryParse(identifier, out var cardValue))
        {
            return Result<IdentifiedPlayer>.Failure(PlayerErrors.InvalidIdentifier);
        }

        var byCard = await lookup.FindByCardAsync(cardValue, property, cancellationToken).ConfigureAwait(false);
        if (byCard.IsFailure && byCard.Error == PlayerErrors.NotFound && property.KeyedAccountNumberAllowed)
        {
            var byNumber = await lookup.FindByPrintedNumberAsync(cardValue, property, cancellationToken).ConfigureAwait(false);
            return Accept(byNumber, PlayerLookupMethod.KeyedNumber);
        }

        return Accept(byCard, PlayerLookupMethod.Card);
    }

    private static Result<IdentifiedPlayer> Accept(Result<PlayerSnapshot> found, PlayerLookupMethod method)
    {
        if (found.IsFailure)
        {
            return Result<IdentifiedPlayer>.Failure(found.Error);
        }

        return PlayerValidator.FindRejection(found.Value) is { } rejection
            ? Result<IdentifiedPlayer>.Failure(rejection)
            : Result<IdentifiedPlayer>.Success(new IdentifiedPlayer(found.Value, method));
    }
}
