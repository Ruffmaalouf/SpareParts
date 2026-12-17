using System.Data;
using Dapper;
using SpareParts.Infrastructure.Services;

namespace SpareParts.Infrastructure.Data;

public sealed class WhatsAppMediaRepository
{
    private const int MaxAttempts = 10;
    private readonly DbSession _session;

    public WhatsAppMediaRepository(DbSession session)
    {
        _session = session;
    }

    public void AddPending(int messageId, WhatsAppMediaReference media)
    {
        const string sql = @"
INSERT INTO dbo.WhatsAppMedia (MessageId, TenantId, MediaType, MimeType, FileName, SourceUrl)
VALUES (@MessageId, @TenantId, @MediaType, LEFT(@MimeType, 150), LEFT(@FileName, 255), @SourceUrl);";

        _session.Connection.Execute(
            sql,
            new
            {
                MessageId = messageId,
                _session.TenantId,
                media.MediaType,
                media.MimeType,
                media.FileName,
                SourceUrl = media.Link
            },
            _session.Transaction);
    }

    /// <summary>Keeps a photo sent from the app. It has no link to download from.</summary>
    public void AddStored(int messageId, string mediaType, string mimeType, string fileName, byte[] content)
    {
        const string sql = @"
INSERT INTO dbo.WhatsAppMedia (MessageId, TenantId, MediaType, MimeType, FileName, Content, Status, StoredAt)
VALUES (@MessageId, @TenantId, @MediaType, LEFT(@MimeType, 150), LEFT(@FileName, 255), @Content, N'Stored', SYSUTCDATETIME());";

        var parameters = new DynamicParameters();
        parameters.Add("MessageId", messageId);
        parameters.Add("TenantId", _session.TenantId);
        parameters.Add("MediaType", mediaType);
        parameters.Add("MimeType", mimeType);
        parameters.Add("FileName", fileName);
        parameters.Add("Content", content, DbType.Binary, size: -1);
        _session.Connection.Execute(sql, parameters, _session.Transaction);
    }

    public IReadOnlyList<PendingWhatsAppMedia> GetPending(int take)
    {
        const string sql = @"
SELECT TOP (@Take) Id, MediaType, SourceUrl
FROM dbo.WhatsAppMedia
WHERE Status = N'Pending'
  AND TenantId = @TenantId
  AND NextAttemptAt <= SYSUTCDATETIME()
ORDER BY NextAttemptAt, Id;";

        return _session.Connection.Query<PendingWhatsAppMedia>(
            sql,
            new { Take = take, _session.TenantId },
            _session.Transaction).ToList();
    }

    public void MarkStored(int id, byte[] content, VoiceNoteInfo? voiceNote)
    {
        const string sql = @"
UPDATE dbo.WhatsAppMedia
SET Content = @Content,
    DurationSeconds = @DurationSeconds,
    Waveform = @Waveform,
    Status = N'Stored',
    StoredAt = SYSUTCDATETIME()
WHERE Id = @Id AND TenantId = @TenantId;";

        var parameters = new DynamicParameters();
        parameters.Add("Id", id);
        parameters.Add("TenantId", _session.TenantId);
        parameters.Add("DurationSeconds", voiceNote?.DurationSeconds);
        parameters.Add("Waveform", voiceNote?.Waveform);
        parameters.Add("Content", content, DbType.Binary, size: -1);
        _session.Connection.Execute(sql, parameters, _session.Transaction);
    }

    /// <summary>Retries after 2, 4, 8... minutes and gives up after the tenth failure (about 17 hours).</summary>
    public void MarkAttemptFailed(int id)
    {
        const string sql = @"
UPDATE dbo.WhatsAppMedia
SET Attempts = Attempts + 1,
    Status = CASE WHEN Attempts + 1 >= @MaxAttempts THEN N'Failed' ELSE Status END,
    NextAttemptAt = DATEADD(MINUTE, POWER(2, Attempts + 1), SYSUTCDATETIME())
WHERE Id = @Id AND TenantId = @TenantId;";

        _session.Connection.Execute(
            sql,
            new { Id = id, MaxAttempts, _session.TenantId },
            _session.Transaction);
    }

    public WhatsAppMediaContent? GetContent(int messageId)
    {
        const string sql = @"
SELECT TOP (1) media.MediaType, media.MimeType, media.FileName, media.Content
FROM dbo.WhatsAppMedia media
INNER JOIN dbo.OutboundMessages message ON message.Id = media.MessageId
WHERE media.MessageId = @MessageId
  AND media.Status = N'Stored'
  AND (@TenantId = 0 OR message.TenantId = @TenantId)
ORDER BY media.Id;";

        return _session.Connection.QuerySingleOrDefault<WhatsAppMediaContent>(
            sql,
            new { MessageId = messageId, _session.TenantId },
            _session.Transaction);
    }
}
