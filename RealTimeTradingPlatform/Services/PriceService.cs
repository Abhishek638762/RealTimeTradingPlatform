using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using RealTimeTradingPlatform.Models;
using RealTimeTradingPlatform.Hubs;

namespace RealTimeTradingPlatform.Services
{
    public class PriceService
    {
        private readonly ConcurrentDictionary<string, PriceModel> _prices = new();

        private readonly IHubContext<PriceHub> _hubContext;

        public PriceService(IHubContext<PriceHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task<bool> UpdatePriceAsync(PriceModel price)
        {
            // 1. Validate price object
            if (price == null)
                return false;

            // 2. Normalize symbol
            price.Symbol = price.Symbol?.Trim().ToUpperInvariant() ?? "";

            if (string.IsNullOrWhiteSpace(price.Symbol))
                return false;

            // 3. Validate Bid and Ask
            if (price.Bid <= 0 || price.Ask <= 0)
                return false;

            if (price.Ask < price.Bid)
                return false;

            // 4. Validate timestamp
            if (price.Timestamp == default)
                return false;

            bool updated = false;

            // 5. Update only if timestamp is newer
            while (true)
            {
                if (_prices.TryGetValue(price.Symbol, out var existingPrice))
                {
                    if (price.Timestamp <= existingPrice.Timestamp)
                        return false;

                    updated = _prices.TryUpdate(
                        price.Symbol,
                        price,
                        existingPrice
                    );
                }
                else
                {
                    updated = _prices.TryAdd(price.Symbol, price);
                }

                if (updated)
                    break;
            }

            // 6. Broadcast accepted price through SignalR
            await _hubContext.Clients.All.SendAsync(
                "ReceivePrice",
                price
            );

            return true;
        }

        public List<PriceModel> GetAllPrices()
        {
            return _prices.Values.ToList();
        }

        public PriceModel? GetPriceBySymbol(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                return null;

            symbol = symbol.Trim().ToUpperInvariant();

            _prices.TryGetValue(symbol, out var price);

            return price;
        }
    }
}