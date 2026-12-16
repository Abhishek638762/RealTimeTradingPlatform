using Microsoft.EntityFrameworkCore;
using RealTimeTradingPlatform.Data;
using RealTimeTradingPlatform.Models;

namespace RealTimeTradingPlatform.Services
{
    public class PositionService
    {
        private readonly TradingDbContext _context;
        private readonly PriceService _priceService;

        public PositionService(
            TradingDbContext context,
            PriceService priceService)
        {
            _context = context;
            _priceService = priceService;
        }

        public async Task<List<PositionModel>> GetPositionsAsync()
        {
            var trades = await _context.Trades
                .AsNoTracking()
                .Where(t => t.Status == "Executed")
                .OrderBy(t => t.Timestamp)
                .ThenBy(t => t.TradeId)
                .ToListAsync();

            var positions = new List<PositionModel>();

            var groupedTrades = trades
                .GroupBy(t => t.Symbol, StringComparer.OrdinalIgnoreCase);

            foreach (var group in groupedTrades)
            {
                decimal buyQuantity = group
                    .Where(t => string.Equals(
                        t.Side, "Buy",
                        StringComparison.OrdinalIgnoreCase))
                    .Sum(t => t.Quantity);

                decimal sellQuantity = group
                    .Where(t => string.Equals(
                        t.Side, "Sell",
                        StringComparison.OrdinalIgnoreCase))
                    .Sum(t => t.Quantity);

                // FIFO open positions
                var openLots = new List<(string Side, decimal Quantity, decimal Price)>();

                decimal realizedPnL = 0;

                foreach (var trade in group)
                {
                    decimal remainingQuantity = trade.Quantity;

                    string side = trade.Side.ToUpperInvariant();

                    if (side != "BUY" && side != "SELL")
                        continue;

                    // Match opposite open positions using FIFO
                    for (int i = 0;
                         i < openLots.Count && remainingQuantity > 0;)
                    {
                        var lot = openLots[i];

                        if (lot.Side == side)
                        {
                            i++;
                            continue;
                        }

                        decimal matchedQuantity = Math.Min(
                            remainingQuantity,
                            lot.Quantity
                        );

                        if (lot.Side == "BUY")
                        {
                            realizedPnL +=
                                (trade.Price - lot.Price) * matchedQuantity;
                        }
                        else
                        {
                            realizedPnL +=
                                (lot.Price - trade.Price) * matchedQuantity;
                        }

                        remainingQuantity -= matchedQuantity;

                        decimal remainingLotQuantity =
                            lot.Quantity - matchedQuantity;

                        if (remainingLotQuantity == 0)
                        {
                            openLots.RemoveAt(i);
                        }
                        else
                        {
                            openLots[i] = (
                                lot.Side,
                                remainingLotQuantity,
                                lot.Price
                            );

                            i++;
                        }
                    }

                    // Any unmatched quantity becomes a new open position
                    if (remainingQuantity > 0)
                    {
                        openLots.Add((
                            side,
                            remainingQuantity,
                            trade.Price
                        ));
                    }
                }

                decimal netPosition = buyQuantity - sellQuantity;

                decimal openQuantity = openLots.Sum(x => x.Quantity);

                decimal averageOpenPrice = openQuantity > 0
                    ? openLots.Sum(x => x.Quantity * x.Price) / openQuantity
                    : 0;

                decimal currentPrice = 0;
                decimal unrealizedPnL = 0;

                var marketPrice = _priceService.GetPriceBySymbol(group.Key);

                if (marketPrice != null)
                {
                    currentPrice = netPosition >= 0
                        ? marketPrice.Bid
                        : marketPrice.Ask;

                    foreach (var lot in openLots)
                    {
                        if (lot.Side == "BUY")
                        {
                            unrealizedPnL +=
                                (marketPrice.Bid - lot.Price) * lot.Quantity;
                        }
                        else
                        {
                            unrealizedPnL +=
                                (lot.Price - marketPrice.Ask) * lot.Quantity;
                        }
                    }
                }

                positions.Add(new PositionModel
                {
                    Symbol = group.Key,
                    BuyQuantity = buyQuantity,
                    SellQuantity = sellQuantity,
                    NetPosition = netPosition,
                    AverageOpenPrice = averageOpenPrice,
                    CurrentPrice = currentPrice,
                    RealizedPnL = realizedPnL,
                    UnrealizedPnL = unrealizedPnL,
                    TotalPnL = realizedPnL + unrealizedPnL
                });
            }

            return positions;
        }
    }
}