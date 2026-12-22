using System.Text;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Database names of the ledger: tables, constraints and the text stored for each enum value.</summary>
internal static class LedgerNames
{
    public const string ToastTransactionTable = "toast_transaction";
    public const string LedgerEntryTable = "ledger_entry";
    public const string HistoryTable = "ledger_entry_history";

    public const string ToastTransactionKey = "ux_toast_transaction_guid_type";
    public const string IdempotencyKeyIndex = "ux_ledger_entry_idempotency_key";
    public const string OneCreditPerDebitIndex = "ux_ledger_entry_one_credit_per_debit";

    public static readonly string Pending = Text(LedgerEntryStatus.Pending);

    /// <summary>Enum value as stored: upper case with underscores, e.g. <c>SafetyNet</c> → <c>SAFETY_NET</c>.</summary>
    public static string Text<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        var name = value.ToString();
        var text = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]))
            {
                text.Append('_');
            }

            text.Append(char.ToUpperInvariant(name[i]));
        }

        return text.ToString();
    }

    /// <summary>Reads a stored enum value.</summary>
    public static TEnum Parse<TEnum>(string text)
        where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Single(v => Text(v) == text);
}
