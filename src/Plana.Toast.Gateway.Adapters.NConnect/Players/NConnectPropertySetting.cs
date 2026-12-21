using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>One property setting read by name (N-11, V-14). Never read the full list: it holds credentials (O-46).</summary>
internal sealed class NConnectPropertySetting
{
    [JsonPropertyName("SettingValue")]
    public string? SettingValue { get; init; }
}
