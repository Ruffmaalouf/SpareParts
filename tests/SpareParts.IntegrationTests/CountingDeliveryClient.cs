using SpareParts.Infrastructure.Services;

namespace SpareParts.IntegrationTests;

/// <summary>Pretends to send and remembers what it was asked to. One answer can be set in advance.</summary>
internal sealed class CountingDeliveryClient : ICommunicationDeliveryClient
{
    public int Calls { get; private set; }
    public CommunicationPreparedMessage? LastMessage { get; private set; }
    public string NextStatus { get; set; } = "Sent";

    public Task<CommunicationDeliveryResult> SendAsync(
        CommunicationPreparedMessage message,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastMessage = message;
        var status = NextStatus;
        NextStatus = "Sent";
        return Task.FromResult(new CommunicationDeliveryResult
        {
            Status = status,
            Provider = "Test",
            ProviderMessageId = $"test-{message.MessageId}",
            SentAt = DateTime.UtcNow
        });
    }
}
