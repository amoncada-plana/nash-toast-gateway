using System.Net;
using System.Text;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Toast;

/// <summary>Plays Toast: answers each request with the reply for its path and records what was sent.</summary>
internal sealed class ToastStub : HttpMessageHandler
{
    private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> _replies = new(StringComparer.Ordinal);

    public List<(HttpMethod Method, string Path, string? Authorization, string? Restaurant, string Body)> Requests { get; } = [];

    public int Count(string path) => Requests.Count(r => r.Path == path);

    /// <summary>Queues a reply for the path; the last reply of a path repeats.</summary>
    public ToastStub On(string path, HttpStatusCode status, string? json = null)
    {
        if (!_replies.TryGetValue(path, out var queue))
        {
            _replies[path] = queue = new Queue<Func<HttpResponseMessage>>();
        }

        queue.Enqueue(() => new HttpResponseMessage(status)
        {
            Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
        });
        return this;
    }

    public ToastStub OnLogin(string token = "tok-1", long expiresIn = 86400) => On(
        "/authentication/v1/authentication/login",
        HttpStatusCode.OK,
        $$"""{"token":{"tokenType":"Bearer","accessToken":"{{token}}","expiresIn":{{expiresIn}},"scope":null},"status":"SUCCESS"}""");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        Requests.Add((
            request.Method,
            request.RequestUri!.AbsolutePath,
            request.Headers.Authorization?.ToString(),
            request.Headers.TryGetValues("Toast-Restaurant-External-ID", out var values) ? values.Single() : null,
            body));

        if (!_replies.TryGetValue(request.RequestUri.AbsolutePath, out var queue))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        return (queue.Count > 1 ? queue.Dequeue() : queue.Peek())();
    }
}
