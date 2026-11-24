using System.Reflection;

namespace Plana.Toast.Gateway.Infrastructure.Tests;

/// <summary>D-18 dependency rule for Plana.Toast.Gateway.Infrastructure.</summary>
public sealed class DependencyRuleTests
{
    private static readonly string[] Forbidden = ["Plana.Toast.Gateway.Adapters", "Plana.Toast.Gateway.Api", "Plana.Toast.Gateway.Workers"];

    [Fact]
    public void Infrastructure_DoesNotReference_AdaptersOrHosts()
    {
        var referenced = Assembly.Load("Plana.Toast.Gateway.Infrastructure").GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name => Forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal)));
    }
}
