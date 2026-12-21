using System.Diagnostics.CodeAnalysis;

using Serilog.Core;
using Serilog.Events;

namespace Plana.Toast.Gateway.Api.Logging;

/// <summary>
/// Last line of defense for "never log card or player data": any gateway object passed to a log call as
/// <c>{@Object}</c> is written as its type name only.
/// </summary>
internal sealed class SensitiveDataPolicy : IDestructuringPolicy
{
    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        var type = value.GetType();
        if (type.Namespace?.StartsWith("Plana.Toast.Gateway", StringComparison.Ordinal) is true && !type.IsEnum)
        {
            result = new ScalarValue(type.Name);
            return true;
        }

        result = null;
        return false;
    }
}
