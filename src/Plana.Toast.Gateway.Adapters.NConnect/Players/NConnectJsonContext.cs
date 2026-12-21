using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>Source-generated JSON metadata for nConnect reads.</summary>
[JsonSerializable(typeof(NConnectPlayerPage))]
[JsonSerializable(typeof(NConnectPlayerInfo))]
[JsonSerializable(typeof(NConnectPlayerCard[]))]
[JsonSerializable(typeof(NConnectPlayerStop[]))]
[JsonSerializable(typeof(NConnectPropertySetting))]
[JsonSerializable(typeof(NConnectErrorBody))]
internal sealed partial class NConnectJsonContext : JsonSerializerContext;
