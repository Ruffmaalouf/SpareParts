using SpareParts.Domain.Communications;
using SpareParts.Infrastructure.Data;
using SpareParts.Infrastructure.Interfaces;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Stores what arrives on the linked WhatsApp number: customer messages, messages sent from the
/// phone, the imported history and delivery updates. Every event may arrive more than once and in
/// any order, so storing is idempotent. Callers must verify the event's signature first.
/// </summary>
public sealed class WhatsAppSyncService
{
    private const int MaxNameLength = 200;
    private const int MaxErrorLength = 1000;

    private readonly ISqlConnectionFactory _factory;
    private readonly CommunicationOptions _options;

    public WhatsAppSyncService(ISqlConnectionFactory factory, CommunicationOptions options)
    {
        _factory = factory;
        _options = options;
    }

    public WhatsAppSyncOutcome Apply(WhatsAppWebhookEvent webhookEvent)
    {
        if (webhookEvent.Message is { } message && IsLinkedNumber(message.BusinessPhone))
        {
            return Store(message, webhookEvent.IsHistory);
        }

        if (webhookEvent.StatusUpdate is { } update && IsLinkedNumber(update.BusinessPhone))
        {
            return UpdateStatus(update);
        }

        return WhatsAppSyncOutcome.Ignored;
    }

    private WhatsAppSyncOutcome Store(WhatsAppSyncedMessage message, bool isHistory)
    {
        var phone = PhoneNumberNormalizer.FromInternational(message.CustomerPhone);
        var conversationKey = phone.Length > 0 ? phone : message.CustomerUserId?.Trim();
        if (string.IsNullOrEmpty(conversationKey))
        {
            return WhatsAppSyncOutcome.Ignored;
        }

        using var session = new DbSession(_factory, _options.YCloud.TenantId);
        var messages = new OutboundMessagesRepository(session);
        var knownName = string.IsNullOrWhiteSpace(message.CustomerName)
            ? messages.FindContactName(conversationKey)
            : message.CustomerName;
        var contact = phone.Length > 0
            ? MessageContactResolver.Resolve(session, phone, knownName)
            : new ResolvedRecipient("Manual", null, knownName ?? conversationKey, conversationKey);

        var id = messages.InsertIfNew(new OutboundMessageRecord
        {
            Direction = message.IsFromCustomer ? "Inbound" : "Outbound",
            Channel = nameof(CommunicationChannel.WhatsApp),
            RecipientKind = contact.Kind,
            RecipientId = contact.Id,
            RecipientName = Truncate(contact.Name, MaxNameLength),
            RecipientPhone = conversationKey,
            TemplateKey = message.IsFromCustomer ? "Inbound" : "WhatsAppPhone",
            ReferenceType = "Conversation",
            Body = message.Body,
            AttachmentCount = message.Media == null ? 0 : 1,
            Status = message.Status,
            Provider = CommunicationOptions.YCloudProvider,
            ProviderMessageId = message.ProviderMessageId,
            ProviderStatus = message.ProviderStatus,
            CreatedAt = message.SentAtUtc,
            SentAt = message.IsFromCustomer ? null : message.SentAtUtc
        });

        if (id == null)
        {
            return WhatsAppSyncOutcome.Duplicate;
        }

        if (message.Media != null)
        {
            new WhatsAppMediaRepository(session).AddPending(id.Value, message.Media);
        }

        // Old messages are not news, and answering on the phone means the chat was read there.
        if (isHistory || !message.IsFromCustomer)
        {
            new WhatsAppChatReadsRepository(session).MarkReadThrough(conversationKey, message.SentAtUtc);
        }

        session.Commit();
        return WhatsAppSyncOutcome.Stored;
    }

    private WhatsAppSyncOutcome UpdateStatus(WhatsAppStatusUpdate update)
    {
        using var session = new DbSession(_factory, _options.YCloud.TenantId);
        var updated = new OutboundMessagesRepository(session).ApplyStatusUpdate(
            update.ProviderMessageId,
            update.LocalMessageId,
            update.Status,
            update.ProviderStatus,
            update.ErrorMessage == null ? null : Truncate(update.ErrorMessage, MaxErrorLength));
        session.Commit();
        return updated ? WhatsAppSyncOutcome.StatusUpdated : WhatsAppSyncOutcome.Ignored;
    }

    private bool IsLinkedNumber(string? phone)
    {
        var linked = PhoneNumberNormalizer.FromInternational(_options.YCloud.BusinessPhone);
        return linked.Length > 0
            && string.Equals(PhoneNumberNormalizer.FromInternational(phone), linked, StringComparison.Ordinal);
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}
