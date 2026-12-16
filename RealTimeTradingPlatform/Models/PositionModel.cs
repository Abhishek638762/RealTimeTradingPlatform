namespace RealTimeTradingPlatform.Models
{
    public class PositionModel
    {
        public string Symbol { get; set; } = string.Empty;

        public decimal BuyQuantity { get; set; }

        public decimal SellQuantity { get; set; }

        public decimal NetPosition { get; set; }

        public decimal AverageOpenPrice { get; set; }

        public decimal CurrentPrice { get; set; }

        public decimal RealizedPnL { get; set; }

        public decimal UnrealizedPnL { get; set; }

        public decimal TotalPnL { get; set; }
    }
}