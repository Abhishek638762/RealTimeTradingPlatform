namespace RealTimeTradingPlatform.Models
{
    public class OrderModel
    {
        public int OrderId { get; set; }

        public string Symbol { get; set; } = string.Empty;

        public string Side { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public string OrderType { get; set; } = "Market";

        public DateTime CreatedAt { get; set; }



    }
}
