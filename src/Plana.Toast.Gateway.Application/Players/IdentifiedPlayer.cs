using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Players;

/// <summary>An accepted player and how staff identified them.</summary>
public sealed record IdentifiedPlayer(PlayerSnapshot Snapshot, PlayerLookupMethod Method)
{
    /// <summary>Balances may be shown: not a name / phone / email search (D-20) and no privacy flag (UC-01 A3).</summary>
    public bool CanShowBalances => Method is not PlayerLookupMethod.Search && !Snapshot.IsPrivate;
}
