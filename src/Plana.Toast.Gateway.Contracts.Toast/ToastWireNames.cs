using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast;

/// <summary>
/// Maps Toast enum wire names (e.g. <c>LOYALTY_REDEEM</c>) to and from the contract enums. The wire names come from
/// each member's <see cref="JsonStringEnumMemberNameAttribute"/>, so JSON and header parsing share one source.
/// </summary>
public static class ToastWireNames
{
    private static readonly ConcurrentDictionary<Type, object> Cache = new();

    /// <summary>
    /// Parses an exact (case-sensitive) wire name. Returns false for null, unknown or differently-cased values.
    /// </summary>
    public static bool TryParse<TEnum>(string? wireName, out TEnum value)
        where TEnum : struct, Enum
    {
        if (wireName is not null && Maps<TEnum>().FromWire.TryGetValue(wireName, out value))
        {
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Returns the wire name of an enum member.</summary>
    public static string ToWireName<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        Maps<TEnum>().ToWire.TryGetValue(value, out var name)
            ? name
            : throw new ArgumentOutOfRangeException(nameof(value), value, "Value has no Toast wire name.");

    private static WireMaps<TEnum> Maps<TEnum>()
        where TEnum : struct, Enum =>
        (WireMaps<TEnum>)Cache.GetOrAdd(typeof(TEnum), static _ => WireMaps<TEnum>.Build());

    private sealed record WireMaps<TEnum>(FrozenDictionary<string, TEnum> FromWire, FrozenDictionary<TEnum, string> ToWire)
        where TEnum : struct, Enum
    {
        public static WireMaps<TEnum> Build()
        {
            var pairs = typeof(TEnum)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (
                    Value: (TEnum)f.GetValue(null)!,
                    Name: f.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
                        ?? throw new InvalidOperationException($"{typeof(TEnum).Name}.{f.Name} has no wire name.")))
                .ToList();

            return new WireMaps<TEnum>(
                pairs.ToFrozenDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal),
                pairs.ToFrozenDictionary(p => p.Value, p => p.Name));
        }
    }
}
