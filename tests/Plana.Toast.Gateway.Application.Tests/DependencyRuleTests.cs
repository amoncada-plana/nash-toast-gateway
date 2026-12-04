using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Tests;

/// <summary>D-18: Application never references Adapters.* or Infrastructure.</summary>
public sealed class DependencyRuleTests
{
    [Fact]
    public void Application_DoesNotReference_AdaptersOrInfrastructure()
    {
        var referenced = typeof(Error).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name =>
            name.StartsWith("Plana.Toast.Gateway.Adapters", StringComparison.Ordinal) ||
            name.StartsWith("Plana.Toast.Gateway.Infrastructure", StringComparison.Ordinal));
    }
}
