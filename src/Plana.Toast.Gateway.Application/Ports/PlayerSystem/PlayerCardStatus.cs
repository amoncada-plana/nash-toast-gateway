namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>State of the card that was swiped.</summary>
public sealed record PlayerCardStatus(bool IsActive, bool IsLost, bool IsExpired, bool IsPinProtected);
