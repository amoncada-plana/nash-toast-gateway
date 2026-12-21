using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Players;

/// <summary>Content of the opaque player token: who, at which property, and how the player was identified.</summary>
public sealed record PlayerToken(string PropertyId, PlayerRef Player, PlayerLookupMethod Method);
