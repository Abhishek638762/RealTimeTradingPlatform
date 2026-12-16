using Microsoft.EntityFrameworkCore;
using RealTimeTradingPlatform.Data;
using RealTimeTradingPlatform.Models;

namespace RealTimeTradingPlatform.Services
{
    public class TradeService
    {
        private readonly TradingDbContext _context;

        public TradeService(TradingDbContext context)
        {
            _context = context;
        }

        // Save trade into SQL Server
        public async Task<TradeModel> AddTradeAsync(TradeModel trade)
        {
            trade.Timestamp = DateTime.UtcNow;

            _context.Trades.Add(trade);

            await _context.SaveChangesAsync();

            return trade;
        }

        // Get all trades from SQL Server
        public async Task<List<TradeModel>> GetAllTradesAsync()
        {
            return await _context.Trades
                .OrderByDescending(t => t.Timestamp)
                .ToListAsync();
        }
    }
}