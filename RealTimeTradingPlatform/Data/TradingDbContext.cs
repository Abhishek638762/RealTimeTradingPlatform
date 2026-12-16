using Microsoft.EntityFrameworkCore;
using RealTimeTradingPlatform.Models;

namespace RealTimeTradingPlatform.Data
{
    public class TradingDbContext : DbContext
    {
        public TradingDbContext(DbContextOptions<TradingDbContext> options)
            : base(options)
        {
        }

        public DbSet<TradeModel> Trades { get; set; }
    }
}