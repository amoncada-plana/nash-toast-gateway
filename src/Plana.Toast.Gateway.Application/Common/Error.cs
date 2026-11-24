namespace Plana.Toast.Gateway.Application.Common;

/// <summary>
/// An expected failure (decline, insufficient balance, over limit, ...): a stable machine-readable code and a
/// message for logs. Never put card data, tokens or full player IDs in <see cref="Message"/>.
/// </summary>
/// <param name="Code">Stable code, e.g. <c>player.not_found</c>. Mapped to a Toast response code at the API edge.</param>
/// <param name="Message">Human-readable detail for logs.</param>
public readonly record struct Error(string Code, string Message);
