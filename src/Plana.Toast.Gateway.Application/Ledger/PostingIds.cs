using System.Security.Cryptography;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>
/// Idempotency keys sent to the player system (nConnect ExternalTransactionId, at most 20 characters, D-05).
/// A debit is <c>D</c> + 18 random characters; its credit is <c>C</c> + the same 18 characters, so a void and the refund
/// safety net send the same key and the player system refuses the second credit (ledger-schema-proposal.md §2.5).
/// </summary>
public static class PostingIds
{
    /// <summary>Length of every key.</summary>
    public const int Length = 19;

    private const char DebitPrefix = 'D';
    private const char CreditPrefix = 'C';

    // Crockford base32: no I, L, O or U, so a key read aloud or retyped is not mistaken. 18 characters = 90 random bits.
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>A new random debit key.</summary>
    public static string NewDebit() => DebitPrefix + RandomNumberGenerator.GetString(Alphabet, Length - 1);

    /// <summary>The credit key that belongs to <paramref name="debitKey"/>.</summary>
    public static string CreditFor(string debitKey)
    {
        if (!IsDebit(debitKey))
        {
            throw new ArgumentException("Not a debit key.", nameof(debitKey));
        }

        return CreditPrefix + debitKey[1..];
    }

    /// <summary>True when the value has the form of a debit key.</summary>
    public static bool IsDebit(string? key) => HasForm(key, DebitPrefix);

    /// <summary>True when the value has the form of a credit key.</summary>
    public static bool IsCredit(string? key) => HasForm(key, CreditPrefix);

    private static bool HasForm(string? key, char prefix) =>
        key is { Length: Length } && key[0] == prefix && key.AsSpan(1).IndexOfAnyExcept(Alphabet) < 0;
}
