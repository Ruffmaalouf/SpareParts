using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpareParts.Infrastructure.Services;

namespace SpareParts.Api.Controllers;

/// <summary>
/// Receives events for the shop's linked WhatsApp number and serves the photos, voice notes and
/// files that came with them.
/// </summary>
[ApiController]
[Route("api/communications/whatsapp")]
[Authorize]
public sealed class WhatsAppWebhookController : SparePartsControllerBase
{
    private const int MaxEventBytes = 2 * 1024 * 1024;

    // Files come from customers, so only types a browser shows without running anything are served
    // as themselves. Everything else is a plain download.
    private static readonly HashSet<string> InlineMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp",
        "audio/ogg", "audio/mpeg", "audio/mp4", "audio/aac", "audio/amr",
        "video/mp4", "video/3gpp"
    };

    private readonly WhatsAppSyncService _sync;
    private readonly WhatsAppMediaService _media;
    private readonly CommunicationOptions _options;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        WhatsAppSyncService sync,
        WhatsAppMediaService media,
        CommunicationOptions options,
        ILogger<WhatsAppWebhookController> logger)
    {
        _sync = sync;
        _media = media;
        _options = options;
        _logger = logger;
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    [RequestSizeLimit(MaxEventBytes)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        if (!_options.HasYCloud)
        {
            return NotFound();
        }

        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, cancellationToken);
        var body = buffer.ToArray();

        if (!YCloudSignatureVerifier.IsValid(
                body,
                Request.Headers[YCloudSignatureVerifier.HeaderName].ToString(),
                _options.YCloud.WebhookSecret,
                DateTimeOffset.UtcNow))
        {
            _logger.LogWarning("WhatsApp webhook: rejected a call with a missing or invalid signature.");
            return Unauthorized();
        }

        WhatsAppWebhookEvent webhookEvent;
        try
        {
            webhookEvent = YCloudWebhookParser.Parse(body);
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        // A database error surfaces as a 500 on purpose: the provider then delivers the event again.
        var outcome = _sync.Apply(webhookEvent);
        if (webhookEvent.HistoryProgress is { } progress)
        {
            _logger.LogInformation("WhatsApp history import: {Progress}% ({Outcome}).", progress, outcome);
        }

        return NoContent();
    }

    [HttpGet("messages/{messageId:int}/media")]
    public IActionResult GetMedia(int messageId)
    {
        var media = _media.GetContent(messageId, CurrentTenantId, CurrentUserIsSuperAdmin);
        if (media == null)
        {
            return NotFound();
        }

        // "audio/ogg; codecs=opus" is how WhatsApp labels voice notes.
        var mimeType = media.MimeType?.Split(';', 2)[0].Trim() ?? string.Empty;
        if (InlineMimeTypes.Contains(mimeType))
        {
            return File(media.Content, mimeType, enableRangeProcessing: true);
        }

        var fileName = string.IsNullOrWhiteSpace(media.FileName) ? $"whatsapp-{messageId}" : media.FileName;
        return File(media.Content, "application/octet-stream", fileName);
    }
}
