namespace ReelNest.Api.Acquisition;

public static class AcquisitionSetup
{
    /// <summary>The download queue, the download jobs and the background service that works it off.</summary>
    public static IServiceCollection AddAcquisition(this IServiceCollection services)
    {
        services.AddTransient<DownloadService>();
        services.AddSingleton<DownloadJobs>();
        services.AddSingleton<IStreamDownloadQueue, StreamDownloadQueue>();
        services.AddHostedService<StreamDownloadBackgroundService>();
        return services;
    }
}
