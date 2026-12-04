using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Source-generated System.Text.Json metadata for the tender endpoint. Null members are not written;
/// unknown members in Toast requests are ignored.
/// </summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TenderTransaction))]
[JsonSerializable(typeof(TenderTransactionResponse))]
public sealed partial class TenderJsonContext : JsonSerializerContext;
