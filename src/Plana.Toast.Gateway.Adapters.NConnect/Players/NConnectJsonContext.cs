using System.Text.Json.Serialization;

using Plana.Toast.Gateway.Adapters.NConnect.Postings;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>Source-generated JSON metadata for nConnect reads and postings.</summary>
[JsonSerializable(typeof(NConnectTransactionRequest))]
[JsonSerializable(typeof(NConnectTransaction[]))]
[JsonSerializable(typeof(NConnectTransactionPage))]
[JsonSerializable(typeof(NConnectPlayerPage))]
[JsonSerializable(typeof(NConnectPlayerInfo))]
[JsonSerializable(typeof(NConnectPlayerCard[]))]
[JsonSerializable(typeof(NConnectPlayerStop[]))]
[JsonSerializable(typeof(NConnectPropertySetting))]
[JsonSerializable(typeof(NConnectErrorBody))]
internal sealed partial class NConnectJsonContext : JsonSerializerContext;
