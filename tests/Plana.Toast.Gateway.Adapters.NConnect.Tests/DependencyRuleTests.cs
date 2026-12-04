using System.Reflection;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests;

/// <summary>D-18 dependency rule for Plana.Toast.Gateway.Adapters.NConnect.</summary>
public sealed class DependencyRuleTests
{
    private static readonly string[] Forbidden = ["Plana.Toast.Gateway.Infrastructure", "Plana.Toast.Gateway.Api", "Plana.Toast.Gateway.Workers"];

    [Fact]
    public void AdaptersNConnect_DoesNotReference_InfrastructureOrHosts()
    {
        var referenced = Assembly.Load("Plana.Toast.Gateway.Adapters.NConnect").GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name => Forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal)));
    }
}
