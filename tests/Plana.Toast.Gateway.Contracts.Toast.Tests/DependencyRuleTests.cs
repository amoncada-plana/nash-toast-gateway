using System.Reflection;

namespace Plana.Toast.Gateway.Contracts.Toast.Tests;

/// <summary>D-18 dependency rule for Plana.Toast.Gateway.Contracts.Toast.</summary>
public sealed class DependencyRuleTests
{
    private static readonly string[] Forbidden = ["Plana.Toast.Gateway."];

    [Fact]
    public void ContractsToast_DependsOnNoOtherGatewayProject()
    {
        var referenced = Assembly.Load("Plana.Toast.Gateway.Contracts.Toast").GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name => Forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal)));
    }
}
