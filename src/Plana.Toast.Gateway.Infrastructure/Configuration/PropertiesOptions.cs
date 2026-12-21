namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>
/// Per-property settings from configuration files (D-40). Temporary: they move to PostgreSQL before UAT. Bind it to the
/// configuration root, so <see cref="Properties"/> matches the <c>Properties</c> section.
/// </summary>
public sealed class PropertiesOptions
{
    /// <summary>Properties by id.</summary>
    public IDictionary<string, PropertyEntry> Properties { get; } =
        new Dictionary<string, PropertyEntry>(StringComparer.OrdinalIgnoreCase);
}
