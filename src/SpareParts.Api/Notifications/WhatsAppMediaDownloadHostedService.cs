using SpareParts.Infrastructure.Services;

namespace SpareParts.Api.Notifications;

/// <summary>
/// Downloads photos, voice notes and files from the linked WhatsApp number before their links
/// expire. Does nothing when no number is linked.
/// </summary>
public sealed class WhatsAppMediaDownloadHostedService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CommunicationOptions _options;
    private readonly ILogger<WhatsAppMediaDownloadHostedService> _logger;

    public WhatsAppMediaDownloadHostedService(
        IServiceScopeFactory scopeFactory,
        CommunicationOptions options,
        ILogger<WhatsAppMediaDownloadHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.HasYCloud)
        {
            return;
        }

        using var timer = new PeriodicTimer(PollInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var media = scope.ServiceProvider.GetRequiredService<WhatsAppMediaService>();
            var result = await media.DownloadPendingAsync(cancellationToken);
            if (result.FailedCount > 0)
            {
                _logger.LogWarning(
                    "WhatsApp media: {FailedCount} file(s) could not be downloaded and will be retried.",
                    result.FailedCount);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "WhatsApp media download tick failed.");
        }
    }
}
