using System.Net;

namespace SpareParts.IntegrationTests;

/// <summary>Answers every download with the same content.</summary>
internal sealed class FixedContentHandler(string content) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
        => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content) });
}
