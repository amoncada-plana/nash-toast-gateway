namespace Plana.Toast.Gateway.Api.Inbound;

/// <summary>Settings for requests Toast sends to the gateway.</summary>
internal sealed class ToastInboundOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Toast";

    /// <summary>Static API key given to Toast (D-34). Secret (D-35). Never log it.</summary>
    public string InboundApiKey { get; set; } = string.Empty;

    /// <summary>Previous key, accepted only while Toast switches to the new one (D-34). Remove it afterwards.</summary>
    public string? InboundApiKeyPrevious { get; set; }

    /// <summary>Hard cut-off for a request: Toast gives up after 5 s (T-12).</summary>
    public TimeSpan RequestDeadline { get; set; } = TimeSpan.FromSeconds(4.5);
}
