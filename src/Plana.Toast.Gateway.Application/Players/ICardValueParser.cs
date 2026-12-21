namespace Plana.Toast.Gateway.Application.Players;

/// <summary>Turns what Toast sends for a swipe, scan or keyed entry into the value the player system searches by.</summary>
public interface ICardValueParser
{
    /// <summary>Returns false when the format is not supported.</summary>
    bool TryParse(string value, out string cardValue);
}
