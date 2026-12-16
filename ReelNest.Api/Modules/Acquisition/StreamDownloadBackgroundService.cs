using Microsoft.Extensions.DependencyInjection;

namespace ReelNest.Api.Acquisition;

public sealed class StreamDownloadBackgroundService : BackgroundService
{
    private readonly IStreamDownloadQueue _streamDownloadQueue;
    private readonly DownloadJobs _downloadJobs;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<StreamDownloadBackgroundService> _logger;

    public StreamDownloadBackgroundService(
        IStreamDownloadQueue streamDownloadQueue,
        DownloadJobs downloadJobs,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<StreamDownloadBackgroundService> logger)
    {
        _streamDownloadQueue = streamDownloadQueue;
        _downloadJobs = downloadJobs;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            QueuedStreamDownloadRequest request;

            try
            {
                request = await _streamDownloadQueue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            if (!_downloadJobs.Started(request.JobId))
            {
                _logger.LogInformation(
                    "Skipping download {JobId} for {VideoId}: it was dropped from the queue.",
                    request.JobId,
                    request.VideoId);
                continue;
            }

            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var ytService = scope.ServiceProvider.GetRequiredService<DownloadService>();

                _logger.LogInformation(
                    "Starting queued download {JobId} for {VideoId} with video format {VideoFormatId} and audio format {AudioFormatId}.",
                    request.JobId,
                    request.VideoId,
                    request.VideoFormatId,
                    request.AudioFormatId);

                await ytService.DownloadSelectedStreamsAsync(
                    request.JobId,
                    request.VideoId,
                    request.VideoFormatId,
                    request.AudioFormatId,
                    stoppingToken);

                _downloadJobs.Finished(request.JobId);
                _logger.LogInformation(
                    "Completed queued download {JobId} for {VideoId}.",
                    request.JobId,
                    request.VideoId);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _downloadJobs.Failed(request.JobId, ex.Message);
                _logger.LogError(
                    ex,
                    "Queued download {JobId} failed for {VideoId}. Selected audio format {AudioFormatId}, video format {VideoFormatId}.",
                    request.JobId,
                    request.VideoId,
                    request.AudioFormatId,
                    request.VideoFormatId);
            }
        }
    }
}
