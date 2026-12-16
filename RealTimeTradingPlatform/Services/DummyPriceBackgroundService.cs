using RealTimeTradingPlatform.Models;

namespace RealTimeTradingPlatform.Services
{
    public class DummyPriceBackgroundService : BackgroundService
    {
        private readonly PriceService _priceService;
        private readonly Random _random = new();

        public DummyPriceBackgroundService(PriceService priceService)
        {
            _priceService = priceService;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            var prices = new Dictionary<string, decimal>
            {
                { "BTC-USD", 90000m },
                { "GBPUSD", 1.2700m },
                { "USDJPY", 150.00m }
            };

            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (var item in prices.ToList())
                {
                    string symbol = item.Key;
                    decimal oldPrice = item.Value;

                    decimal movement = symbol switch
                    {
                        "BTC-USD" => 20m,
                        "GBPUSD" => 0.002m,
                        "USDJPY" => 0.02m,
                        _ => 1m
                    };

                    decimal change =
                        ((decimal)_random.NextDouble() * 2 - 1)
                        * movement;

                    decimal newPrice = oldPrice + change;

                    prices[symbol] = newPrice;

                    decimal spread = symbol switch
                    {
                        "BTC-USD" => 0.50m,
                        "GBPUSD" => 0.0001m,
                        "USDJPY" => 0.01m,
                        _ => 0.01m
                    };

                    var marketPrice = new PriceModel
                    {
                        Symbol = symbol,
                        Bid = newPrice - spread / 2,
                        Ask = newPrice + spread / 2,
                        Timestamp = DateTime.UtcNow
                    };

                    await _priceService.UpdatePriceAsync(marketPrice);
                }

                await Task.Delay(2000, stoppingToken);
            }
        }
    }
}