using DPBack.Application.Abstractions;
using DPBack.Application.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DPBack.Application.Services;

public class RefreshTokenBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<RefreshTokenBackgroundService> logger,
    IOptions<RefreshTokenOptions> options,
    TimeProvider time)
    : BackgroundService
{
    private readonly RefreshTokenOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Starting refresh token cleanup background service. Cycle period: {time} hours",
            _options.BackgroundServiceRunIntervalInHours);
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = time.GetUtcNow().UtcDateTime;
            using (var scope = scopeFactory.CreateScope())
            {
                var userRepo = scope.ServiceProvider.GetRequiredService<IUsersRepository>();
                var result = await userRepo.DeleteExpiredTokensAsync(now, stoppingToken);
            }

            await Task.Delay(TimeSpan.FromHours(_options.BackgroundServiceRunIntervalInHours), stoppingToken);
        }
    }
}