using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Source-generated JSON for the outbound Toast API (camelCase, as in the specs).</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ToastLoginRequest))]
[JsonSerializable(typeof(ToastLoginResponse))]
[JsonSerializable(typeof(ToastMetadataResponse))]
[JsonSerializable(typeof(ToastMenusResponse))]
internal sealed partial class ToastApiJsonContext : JsonSerializerContext;
