namespace Plana.Toast.Gateway.Api.Inbound;

/// <summary>Authenticates requests from Toast (D-34). Another scheme can be added without changing endpoints.</summary>
internal interface IInboundAuthenticator
{
    /// <summary>True when the request comes from Toast.</summary>
    bool IsAuthenticated(HttpRequest request);
}
