using Microsoft.Extensions.DependencyInjection;

namespace RealTimeTradingPlatform.Services
{
    public class TradingBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TradingWebSocketService _webSocketService;
        private readonly ILogger<TradingBackgroundService> _logger;

        public TradingBackgroundService(
            IServiceScopeFactory scopeFactory,
            TradingWebSocketService webSocketService,
            ILogger<TradingBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _webSocketService = webSocketService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            int retryDelay = 30;
            const int maxRetryDelay = 120;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation(
                        "Starting ActTrader WebSocket service...");

                    await _webSocketService.RunAsync(
                        GetFreshTokenAsync,
                        stoppingToken);

                    if (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    _logger.LogWarning(
                        "WebSocket service stopped unexpectedly.");
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Trading background service failed.");
                }

                if (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(
                        "Restarting WebSocket service in {Delay} seconds.",
                        retryDelay);

                    try
                    {
                        await Task.Delay(
                            TimeSpan.FromSeconds(retryDelay),
                            stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    retryDelay = Math.Min(
                        retryDelay * 2,
                        maxRetryDelay);
                }
            }

            _logger.LogInformation(
                "Trading background service stopped.");
        }

        private async Task<string> GetFreshTokenAsync(
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var authService = scope.ServiceProvider
                .GetRequiredService<TradingAuthService>();

            return await authService.GetTokenAsync();
        }
    }
}