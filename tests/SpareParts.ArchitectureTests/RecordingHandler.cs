using System.Net;
using System.Text;

namespace SpareParts.ArchitectureTests;

/// <summary>Answers every request with the same response and keeps what was asked.</summary>
internal sealed class RecordingHandler(string responseBody, HttpStatusCode statusCode = HttpStatusCode.OK)
    : HttpMessageHandler
{
    public List<RecordedRequest> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests.Add(new RecordedRequest(
            request.RequestUri!.AbsoluteUri,
            request.Headers.TryGetValues("X-API-Key", out var keys) ? keys.Single() : null,
            request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
        };
    }
}
