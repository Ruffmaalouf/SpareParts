using SpareParts.Infrastructure.Data;
using SpareParts.Infrastructure.Interfaces;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Keeps a copy of photos, voice notes and files from WhatsApp. The provider's links expire within
/// days, so each file is downloaded shortly after its message arrives.
/// </summary>
public sealed class WhatsAppMediaService
{
    public const int MaxFileBytes = 25 * 1024 * 1024;
    private const int BatchSize = 10;

    private readonly HttpClient _client;
    private readonly ISqlConnectionFactory _factory;
    private readonly CommunicationOptions _options;

    /// <param name="client">Must not follow redirects: the API key would travel with them.</param>
    /// <param name="factory">Opens the app database.</param>
    /// <param name="options">Holds the linked number's settings.</param>
    public WhatsAppMediaService(HttpClient client, ISqlConnectionFactory factory, CommunicationOptions options)
    {
        _client = client;
        _factory = factory;
        _options = options;
    }

    public WhatsAppMediaContent? GetContent(int messageId, int tenantId, bool isSuperAdmin)
    {
        if (tenantId <= 0 && !isSuperAdmin)
        {
            return null;
        }

        using var session = new DbSession(_factory, isSuperAdmin ? 0 : tenantId);
        var content = new WhatsAppMediaRepository(session).GetContent(messageId);
        session.Commit();
        return content;
    }

    public async Task<WhatsAppMediaDownloadResult> DownloadPendingAsync(CancellationToken cancellationToken)
    {
        if (!_options.HasYCloud)
        {
            return new WhatsAppMediaDownloadResult(0, 0);
        }

        IReadOnlyList<PendingWhatsAppMedia> pending;
        using (var session = new DbSession(_factory, _options.YCloud.TenantId))
        {
            pending = new WhatsAppMediaRepository(session).GetPending(BatchSize);
            session.Commit();
        }

        var stored = 0;
        foreach (var media in pending)
        {
            var content = await TryDownloadAsync(media.SourceUrl, cancellationToken);
            using var session = new DbSession(_factory, _options.YCloud.TenantId);
            var repository = new WhatsAppMediaRepository(session);
            if (content == null)
            {
                repository.MarkAttemptFailed(media.Id);
            }
            else
            {
                var voiceNote = media.MediaType == "audio" ? VoiceNoteReader.Read(content) : null;
                repository.MarkStored(media.Id, content, voiceNote);
                stored++;
            }

            session.Commit();
        }

        return new WhatsAppMediaDownloadResult(stored, pending.Count - stored);
    }

    private async Task<byte[]?> TryDownloadAsync(string sourceUrl, CancellationToken cancellationToken)
    {
        // The API key is only ever sent to the provider's own host.
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(uri.Authority, new Uri(_options.YCloud.BaseUrl).Authority, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Add("X-API-Key", _options.YCloud.ApiKey);
            using var response = await _client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxFileBytes)
            {
                return null;
            }

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxFileBytes)
                {
                    return null;
                }

                buffer.Write(chunk, 0, read);
            }

            return buffer.Length == 0 ? null : buffer.ToArray();
        }
        catch (Exception ex) when (
            ex is HttpRequestException or IOException
            || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }
}
