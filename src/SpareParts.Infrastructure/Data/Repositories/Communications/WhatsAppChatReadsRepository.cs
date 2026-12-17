using Dapper;

namespace SpareParts.Infrastructure.Data;

/// <summary>
/// How far each chat has been read, shared by everyone in the shop. Opening a chat in the app reads
/// up to a message; a reply typed on the phone, or the imported history, reads up to a moment.
/// </summary>
public sealed class WhatsAppChatReadsRepository
{
    private readonly DbSession _session;

    public WhatsAppChatReadsRepository(DbSession session)
    {
        _session = session;
    }

    public void MarkReadToMessage(IReadOnlyCollection<string> phones, int messageId)
    {
        const string sql = @"
INSERT INTO dbo.WhatsAppChatReads (TenantId, Phone)
SELECT DISTINCT ISNULL(m.TenantId, 0), m.RecipientPhone
FROM dbo.OutboundMessages m
WHERE m.RecipientPhone IN @Phones
  AND (@TenantId = 0 OR m.TenantId = @TenantId)
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.WhatsAppChatReads r WITH (UPDLOCK, HOLDLOCK)
      WHERE r.TenantId = ISNULL(m.TenantId, 0) AND r.Phone = m.RecipientPhone
  );

UPDATE dbo.WhatsAppChatReads
SET LastReadMessageId = @MessageId
WHERE Phone IN @Phones
  AND (@TenantId = 0 OR TenantId = @TenantId)
  AND LastReadMessageId < @MessageId;";

        _session.Connection.Execute(
            sql,
            new { Phones = phones, MessageId = messageId, _session.TenantId },
            _session.Transaction);
    }

    public void MarkReadThrough(string phone, DateTime readThroughUtc)
    {
        const string sql = @"
UPDATE dbo.WhatsAppChatReads WITH (UPDLOCK, HOLDLOCK)
SET ReadThroughAt = CASE WHEN ReadThroughAt < @ReadThroughUtc THEN @ReadThroughUtc ELSE ReadThroughAt END
WHERE TenantId = @TenantId AND Phone = @Phone;

IF @@ROWCOUNT = 0
BEGIN
    INSERT INTO dbo.WhatsAppChatReads (TenantId, Phone, ReadThroughAt)
    VALUES (@TenantId, @Phone, @ReadThroughUtc);
END;";

        _session.Connection.Execute(
            sql,
            new { Phone = phone, ReadThroughUtc = readThroughUtc, _session.TenantId },
            _session.Transaction);
    }
}
