using System.ComponentModel.DataAnnotations;

namespace RealTimeTradingPlatform.Models
{
    public class TradeModel
    {
        [Key]
        public int TradeId { get; set; }

        public string Symbol { get; set; } = string.Empty;

        public string Side { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public decimal Price { get; set; }

        public DateTime Timestamp { get; set; }

        public string Status { get; set; } = "Executed";
    }
}