using Dapper;
using SpareParts.Domain.Communications;
using SpareParts.Infrastructure.Services;

namespace SpareParts.Infrastructure.Data
{
    public sealed class OutboundMessagesRepository
    {
        private readonly DbSession _session;

        public OutboundMessagesRepository(DbSession session)
        {
            _session = session;
        }

        public int Insert(OutboundMessageRecord record)
        {
            record.TenantId = _session.TenantId > 0 ? (int?)_session.TenantId : null;

            const string sql = @"INSERT INTO dbo.OutboundMessages
                (Direction, Channel, RecipientKind, RecipientId, RecipientName, RecipientPhone, TemplateKey,
                 ReferenceType, ReferenceId, Body, AttachmentCount, Status, Provider, ProviderMessageId,
                 ProviderStatus, ErrorMessage, CreatedAt, CreatedByUserId, SentAt, TenantId)
                VALUES
                (@Direction, @Channel, @RecipientKind, @RecipientId, @RecipientName, @RecipientPhone, @TemplateKey,
                 @ReferenceType, @ReferenceId, @Body, @AttachmentCount, @Status, @Provider, @ProviderMessageId,
                 @ProviderStatus, @ErrorMessage, @CreatedAt, @CreatedByUserId, @SentAt, @TenantId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return _session.Connection.ExecuteScalar<int>(sql, record, _session.Transaction);
        }

        public void UpdateDeliveryResult(
            int id,
            string status,
            string? provider,
            string? providerMessageId,
            string? providerStatus,
            string? errorMessage,
            DateTime? sentAt)
        {
            const string sql = @"UPDATE dbo.OutboundMessages
                                 SET Status = CASE WHEN Status = N'Sending' THEN @Status ELSE Status END,
                                     Provider = @Provider,
                                     ProviderMessageId = @ProviderMessageId,
                                     ProviderStatus = @ProviderStatus,
                                     ErrorMessage = @ErrorMessage,
                                     SentAt = @SentAt
                                 WHERE Id = @Id AND (@TenantId = 0 OR TenantId = @TenantId);";

            _session.Connection.Execute(sql, new
            {
                Id = id,
                Status = status,
                Provider = provider,
                ProviderMessageId = providerMessageId,
                ProviderStatus = providerStatus,
                ErrorMessage = errorMessage,
                SentAt = sentAt,
                TenantId = _session.TenantId
            }, _session.Transaction);
        }

        /// <summary>
        /// Stores a message received from the provider unless it is already there. Returns the new
        /// id, or null for a repeat. The range lock keeps two simultaneous deliveries of the same
        /// message from both being inserted.
        /// </summary>
        public int? InsertIfNew(OutboundMessageRecord record)
        {
            record.TenantId = _session.TenantId > 0 ? _session.TenantId : null;

            const string sql = @"
INSERT INTO dbo.OutboundMessages
    (Direction, Channel, RecipientKind, RecipientId, RecipientName, RecipientPhone, TemplateKey,
     ReferenceType, ReferenceId, Body, AttachmentCount, Status, Provider, ProviderMessageId,
     ProviderStatus, ErrorMessage, CreatedAt, CreatedByUserId, SentAt, TenantId)
SELECT
     @Direction, @Channel, @RecipientKind, @RecipientId, @RecipientName, @RecipientPhone, @TemplateKey,
     @ReferenceType, @ReferenceId, @Body, @AttachmentCount, @Status, @Provider, @ProviderMessageId,
     @ProviderStatus, @ErrorMessage, @CreatedAt, @CreatedByUserId, @SentAt, @TenantId
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.OutboundMessages WITH (UPDLOCK, HOLDLOCK)
    WHERE ProviderMessageId = @ProviderMessageId
      AND (TenantId = @TenantId OR TenantId IS NULL)
);
SELECT CASE WHEN @@ROWCOUNT = 1 THEN CAST(SCOPE_IDENTITY() AS INT) END;";

            return _session.Connection.ExecuteScalar<int?>(sql, record, _session.Transaction);
        }

        /// <summary>The last real name seen for a conversation, when there is one.</summary>
        public string? FindContactName(string phone)
        {
            const string sql = @"
SELECT TOP (1) RecipientName
FROM dbo.OutboundMessages
WHERE RecipientPhone = @Phone
  AND RecipientName <> RecipientPhone
  AND (@TenantId = 0 OR TenantId = @TenantId)
ORDER BY CreatedAt DESC, Id DESC;";

            return _session.Connection.ExecuteScalar<string?>(
                sql,
                new { Phone = phone, _session.TenantId },
                _session.Transaction);
        }

        /// <summary>
        /// Applies a delivery update when it ranks above the stored status (see
        /// <see cref="WhatsAppMessageStatus.Rank"/>). The local id covers updates that arrive
        /// before the provider's message id was saved.
        /// </summary>
        public bool ApplyStatusUpdate(
            string? providerMessageId,
            int? localMessageId,
            string status,
            string? providerStatus,
            string? errorMessage)
        {
            const string sql = @"
UPDATE dbo.OutboundMessages
SET ErrorMessage = CASE
        WHEN @Status = @Failed THEN @ErrorMessage
        WHEN Status = @Failed THEN NULL
        ELSE ErrorMessage
    END,
    Status = @Status,
    ProviderStatus = @ProviderStatus,
    ProviderMessageId = COALESCE(ProviderMessageId, @ProviderMessageId)
WHERE Direction = N'Outbound'
  AND (TenantId = @TenantId OR TenantId IS NULL)
  AND (ProviderMessageId = @ProviderMessageId
       OR (Id = @LocalMessageId AND ProviderMessageId IS NULL))
  AND CASE Status
        WHEN @Sent THEN @SentRank
        WHEN @Failed THEN @FailedRank
        WHEN @Delivered THEN @DeliveredRank
        WHEN @Read THEN @ReadRank
        ELSE 0
      END < @Rank;";

            return _session.Connection.Execute(
                sql,
                new
                {
                    ProviderMessageId = providerMessageId,
                    LocalMessageId = localMessageId,
                    Status = status,
                    ProviderStatus = providerStatus,
                    ErrorMessage = errorMessage,
                    _session.TenantId,
                    Rank = WhatsAppMessageStatus.Rank(status),
                    WhatsAppMessageStatus.Sent,
                    WhatsAppMessageStatus.Failed,
                    WhatsAppMessageStatus.Delivered,
                    WhatsAppMessageStatus.Read,
                    SentRank = WhatsAppMessageStatus.Rank(WhatsAppMessageStatus.Sent),
                    FailedRank = WhatsAppMessageStatus.Rank(WhatsAppMessageStatus.Failed),
                    DeliveredRank = WhatsAppMessageStatus.Rank(WhatsAppMessageStatus.Delivered),
                    ReadRank = WhatsAppMessageStatus.Rank(WhatsAppMessageStatus.Read)
                },
                _session.Transaction) > 0;
        }

        /// <summary>
        /// Takes a failed chat message for another attempt. Returns null when it is not failed (any
        /// more), so two people pressing "Try again" together send it once.
        /// </summary>
        public FailedChatMessage? ClaimFailedChatMessage(int id)
        {
            const string sql = @"
UPDATE dbo.OutboundMessages
SET Status = N'Sending', ProviderMessageId = NULL, ProviderStatus = NULL, ErrorMessage = NULL
OUTPUT inserted.Id, inserted.Channel, inserted.RecipientKind, inserted.RecipientId, inserted.RecipientName,
       inserted.RecipientPhone, inserted.TemplateKey, inserted.ReferenceType, inserted.Body, inserted.AttachmentCount
WHERE Id = @Id
  AND Direction = N'Outbound'
  AND Status = N'Failed'
  AND ReferenceType = N'Conversation'
  AND (@TenantId = 0 OR TenantId = @TenantId);";

            return _session.Connection.QuerySingleOrDefault<FailedChatMessage>(
                sql,
                new { Id = id, _session.TenantId },
                _session.Transaction);
        }

        /// <summary>
        /// A value that changes whenever a chat screen has something new to show. Delivery updates and
        /// downloads only happen to recent rows, so only those are looked at.
        /// </summary>
        public string GetChatVersion()
        {
            // Summing real hashes: with CHECKSUM_AGG two messages read at the same moment cancel each other out.
            const string sql = @"
SELECT CONCAT(
    (SELECT CONCAT(MAX(Id), '.', SUM(CONVERT(DECIMAL(38, 0), CONVERT(BIGINT, SUBSTRING(HASHBYTES('SHA2_256', CONCAT(Id, '|', Status)), 1, 8)))))
     FROM (SELECT TOP (500) Id, Status FROM dbo.OutboundMessages
           WHERE (@TenantId = 0 OR TenantId = @TenantId) ORDER BY Id DESC) messages),
    '_',
    (SELECT SUM(CONVERT(DECIMAL(38, 0), CONVERT(BIGINT, SUBSTRING(HASHBYTES('SHA2_256', CONCAT(Id, '|', Status)), 1, 8))))
     FROM (SELECT TOP (500) Id, Status FROM dbo.WhatsAppMedia
           WHERE (@TenantId = 0 OR TenantId = @TenantId) ORDER BY Id DESC) media),
    '_',
    (SELECT SUM(CONVERT(DECIMAL(38, 0), CONVERT(BIGINT, SUBSTRING(HASHBYTES('SHA2_256', CONCAT(TenantId, '|', Phone, '|', LastReadMessageId, '|', ReadThroughAt)), 1, 8))))
     FROM dbo.WhatsAppChatReads
     WHERE (@TenantId = 0 OR TenantId = @TenantId)));";

            return _session.Connection.ExecuteScalar<string>(sql, new { _session.TenantId }, _session.Transaction)!;
        }

        public IReadOnlyList<OutboundMessageLogDto> GetRecent(int take)
        {
            const string sql = @"SELECT TOP (@Take)
                                        Id,
                                        Direction,
                                        Channel,
                                        RecipientKind,
                                        RecipientId,
                                        RecipientName,
                                        RecipientPhone,
                                        TemplateKey,
                                        ReferenceType,
                                        ReferenceId,
                                        Body,
                                        AttachmentCount,
                                        Status,
                                        Provider,
                                        ProviderMessageId,
                                        ProviderStatus,
                                        ErrorMessage,
                                        CreatedAt,
                                        SentAt
                                 FROM dbo.OutboundMessages
                                 WHERE (@TenantId = 0 OR TenantId = @TenantId)
                                 ORDER BY CreatedAt DESC, Id DESC;";

            return _session.Connection.Query<OutboundMessageLogDto>(
                sql,
                new { Take = Math.Clamp(take, 1, 200), TenantId = _session.TenantId },
                _session.Transaction).ToList();
        }

        public IReadOnlyList<CommunicationConversationDto> GetConversations(string? search, int take)
        {
            const string sql = @"
WITH FilteredMessages AS
(
    SELECT *
    FROM dbo.OutboundMessages
    WHERE NULLIF(LTRIM(RTRIM(RecipientPhone)), N'') IS NOT NULL
      AND (@TenantId = 0 OR TenantId = @TenantId)
      AND (@Search IS NULL
           OR RecipientName LIKE @Like
           OR RecipientPhone LIKE @Like
           OR Body LIKE @Like)
),
RankedMessages AS
(
    SELECT Id,
           Direction,
           RecipientKind,
           RecipientId,
           RecipientName,
           RecipientPhone,
           Body,
           Status,
           CreatedAt,
           ROW_NUMBER() OVER (PARTITION BY RecipientPhone ORDER BY CreatedAt DESC, Id DESC) AS RowNumber,
           COUNT(1) OVER (PARTITION BY RecipientPhone) AS MessageCount,
           SUM(CASE WHEN Direction = N'Inbound' THEN 1 ELSE 0 END) OVER (PARTITION BY RecipientPhone) AS InboundCount,
           SUM(CASE WHEN Direction = N'Outbound' THEN 1 ELSE 0 END) OVER (PARTITION BY RecipientPhone) AS OutboundCount
    FROM FilteredMessages
),
UnreadMessages AS
(
    SELECT m.RecipientPhone, COUNT(1) AS UnreadCount
    FROM dbo.OutboundMessages m
    LEFT JOIN dbo.WhatsAppChatReads r
        ON r.TenantId = ISNULL(m.TenantId, 0) AND r.Phone = m.RecipientPhone
    WHERE m.Direction = N'Inbound'
      AND (@TenantId = 0 OR m.TenantId = @TenantId)
      AND (r.Phone IS NULL OR (m.Id > r.LastReadMessageId AND m.CreatedAt > r.ReadThroughAt))
    GROUP BY m.RecipientPhone
)
SELECT TOP (@Take)
       ranked.RecipientName,
       ranked.RecipientPhone,
       ranked.RecipientKind,
       ranked.RecipientId,
       LEFT(ranked.Body, 180) AS LastMessagePreview,
       ranked.Direction AS LastDirection,
       ranked.Status AS LastStatus,
       ranked.CreatedAt AS LastMessageAt,
       ranked.MessageCount,
       ranked.InboundCount,
       ranked.OutboundCount,
       ISNULL(unread.UnreadCount, 0) AS UnreadCount
FROM RankedMessages ranked
LEFT JOIN UnreadMessages unread ON unread.RecipientPhone = ranked.RecipientPhone
WHERE ranked.RowNumber = 1
ORDER BY ranked.CreatedAt DESC, ranked.Id DESC;";

            var trimmedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            return _session.Connection.Query<CommunicationConversationDto>(
                sql,
                new
                {
                    Search = trimmedSearch,
                    Like = trimmedSearch == null ? null : $"%{trimmedSearch}%",
                    Take = Math.Clamp(take, 1, 200),
                    TenantId = _session.TenantId
                },
                _session.Transaction).ToList();
        }

        public IReadOnlyList<CommunicationConversationMessageDto> GetMessagesByPhone(IReadOnlyCollection<string> phones, int take)
        {
            const string sql = @"
SELECT *
FROM
(
    SELECT TOP (@Take)
           dbo.OutboundMessages.Id,
           Direction,
           Channel,
           RecipientKind,
           RecipientId,
           RecipientName,
           RecipientPhone,
           TemplateKey,
           ReferenceType,
           ReferenceId,
           Body,
           AttachmentCount,
           Status,
           Provider,
           ProviderMessageId,
           ProviderStatus,
           ErrorMessage,
           CreatedAt,
           SentAt,
           media.MediaType,
           media.MediaStatus,
           media.MediaDurationSeconds,
           media.MediaWaveform
    FROM dbo.OutboundMessages
    OUTER APPLY
    (
        SELECT TOP (1)
               m.MediaType,
               m.Status AS MediaStatus,
               m.DurationSeconds AS MediaDurationSeconds,
               m.Waveform AS MediaWaveform
        FROM dbo.WhatsAppMedia m
        WHERE m.MessageId = dbo.OutboundMessages.Id
        ORDER BY m.Id
    ) media
    WHERE RecipientPhone IN @Phones
      AND (@TenantId = 0 OR TenantId = @TenantId)
    ORDER BY CreatedAt DESC, dbo.OutboundMessages.Id DESC
) recent
ORDER BY CreatedAt, Id;";

            return _session.Connection.Query<CommunicationConversationMessageDto>(
                sql,
                new
                {
                    Phones = phones,
                    Take = Math.Clamp(take, 1, 500),
                    TenantId = _session.TenantId
                },
                _session.Transaction).ToList();
        }
    }
}
