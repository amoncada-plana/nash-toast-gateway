namespace Plana.Toast.Gateway.Application.Players;

/// <summary>
/// Accepts digits only, the one format verified against the player system (V-6). What a Toast device really sends on a
/// swipe is open (O-15); replace this class once a card was tested. Raw track data is rejected, not guessed at.
/// </summary>
public sealed class DigitsCardValueParser : ICardValueParser
{
    private const int MaxDigits = 32;

    /// <inheritdoc />
    public bool TryParse(string value, out string cardValue)
    {
        ArgumentNullException.ThrowIfNull(value);

        var trimmed = value.Trim();
        var isValid = trimmed.Length is > 0 and <= MaxDigits && trimmed.All(char.IsAsciiDigit);
        cardValue = isValid ? trimmed : string.Empty;
        return isValid;
    }
}
