namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>Name, phone or email search. At least one member is set. Never log the values.</summary>
public sealed record PlayerSearchCriteria(string? FirstName, string? LastName, string? Phone, string? Email)
{
    /// <inheritdoc />
    public override string ToString() => nameof(PlayerSearchCriteria);
}
