using UtubeRest.Accounts;
using UtubeRest.Options;
using UtubeRest.Profiles;
using UtubeRest.Service;

namespace UtubeRest
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var configFolder = builder.Configuration["ConfigFolder"] ?? "/home/app/config";
            if (Directory.Exists(configFolder))
                ConfigFolder.EnsureDefaults(configFolder);
            AppSettings.AddConfigFolder(builder.Configuration, configFolder);

            var allowedOrigins = CorsOrigins.From(builder.Configuration);
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowSpecificOrigin",
                    policy => policy.WithOrigins(allowedOrigins)
                                    .AllowAnyHeader()
                                    .AllowAnyMethod()
                                    // The profile cookie (USER-5): needs listed origins, never "*".
                                    .AllowCredentials());
            });

            builder.Services.AddAccounts(builder.Configuration);
            builder.Services.AddProfiles();

            builder.Services.AddOptions<YtDlpOptions>()
                .Bind(builder.Configuration.GetSection("YtDlp"));
            builder.Services.AddOptions<StorageOptions>()
                .Bind(builder.Configuration.GetSection(StorageOptions.Section));
            
            builder.Services.AddTransient<YtService>();
            builder.Services.AddSingleton<IStreamDownloadQueue, StreamDownloadQueue>();
            builder.Services.AddHostedService<StreamDownloadBackgroundService>();

            builder.Services.AddHttpClient();

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();

            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseCors("AllowSpecificOrigin");
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.Run();
        }
    }
}
