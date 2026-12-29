namespace Plana.Toast.Gateway.Application.Tests.Menus;

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
