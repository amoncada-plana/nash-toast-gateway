using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;

namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>
/// Player lookup port (D-18), resolved per property by system key. Failures use <see cref="PlayerErrors"/>.
/// Implementations never throw for timeouts or errors of the player system; they throw only when the caller cancels.
/// </summary>
public interface IPlayerLookup
{
    /// <summary>Finds a player by the value read from the card and reports the state of that card.</summary>
    Task<Result<PlayerSnapshot>> FindByCardAsync(string cardValue, PropertySettings property, CancellationToken cancellationToken);

    /// <summary>Finds a player by the number printed on the card.</summary>
    Task<Result<PlayerSnapshot>> FindByPrintedNumberAsync(string printedNumber, PropertySettings property, CancellationToken cancellationToken);

    /// <summary>Reads a player already identified by an earlier lookup.</summary>
    Task<Result<PlayerSnapshot>> GetAsync(PlayerRef player, PropertySettings property, CancellationToken cancellationToken);

    /// <summary>
    /// What the player took from one account during the current gaming day of the player system, at any outlet or the cage
    /// (D-49 (2)), in the units of the account; never negative. Value the gateway returned for one of its own debits of the
    /// same gaming day is subtracted. Failure (<see cref="PlayerErrors.SystemUnavailable"/>): not known.
    /// </summary>
    Task<Result<decimal>> GetSpentTodayAsync(PlayerRef player, string accountKey, PropertySettings property, CancellationToken cancellationToken);

    /// <summary>Searches by name, phone or email. No match is <see cref="PlayerErrors.NotFound"/>, never an empty list.</summary>
    Task<Result<IReadOnlyList<PlayerSummary>>> SearchAsync(PlayerSearchCriteria criteria, PropertySettings property, CancellationToken cancellationToken);
}
