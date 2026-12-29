namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>Picks the player-system adapter of a property by its system key (D-18).</summary>
public interface IPlayerSystemResolver
{
    /// <summary>The lookup port of the system. Throws when the key is not registered (checked at startup).</summary>
    IPlayerLookup GetLookup(string playerSystem);

    /// <summary>The posting port of the system. Throws when the key is not registered (checked at startup).</summary>
    IValuePosting GetPosting(string playerSystem);
}
