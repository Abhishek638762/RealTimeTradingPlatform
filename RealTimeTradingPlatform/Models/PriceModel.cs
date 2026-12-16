namespace RealTimeTradingPlatform.Models
{
    public class PriceModel
    {
        public string Symbol { get; set; } = string.Empty;

        public decimal Bid { get; set; }

        public decimal Ask { get; set; }

        public DateTime Timestamp { get; set; }


    }
}
