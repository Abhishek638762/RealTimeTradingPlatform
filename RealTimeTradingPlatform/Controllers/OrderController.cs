using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RealTimeTradingPlatform.Models;
using RealTimeTradingPlatform.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace RealTimeTradingPlatform.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrderController : ControllerBase
    {
        private readonly PriceService _priceService;
        private readonly TradeService _tradeService;

        public OrderController(
            PriceService priceService,
            TradeService tradeService)
        {
            _priceService = priceService;
            _tradeService = tradeService;
        }

        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] OrderModel order)
        {
            // 1. Validate order
            if (order == null)
                return BadRequest("Order details are required.");

            // 2. Validate symbol
            if (string.IsNullOrWhiteSpace(order.Symbol))
                return BadRequest("Symbol is required.");

            order.Symbol = order.Symbol.Trim().ToUpperInvariant();

            // 3. Validate quantity
            if (order.Quantity <= 0)
                return BadRequest("Quantity must be greater than zero.");

            // 4. Validate order side
            order.Side = order.Side?.Trim();

            if (!string.Equals(order.Side, "Buy", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(order.Side, "Sell", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Side must be Buy or Sell.");
            }

            order.Side = order.Side!.ToUpperInvariant();

            // 5. Validate order type
            if (!string.Equals(order.OrderType, "Market",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Only Market orders are supported.");
            }

            // 6. Get latest market price
            var price = _priceService.GetPriceBySymbol(order.Symbol);

            if (price == null)
                return BadRequest("Market price not available.");

            // 7. Validate price timestamp
            var currentTime = DateTime.UtcNow;

            if (price.Timestamp == default)
                return BadRequest("Invalid market price timestamp.");

            if (price.Timestamp > currentTime.AddSeconds(5))
                return BadRequest("Market price timestamp is invalid.");

            if (currentTime - price.Timestamp > TimeSpan.FromSeconds(15))
                return BadRequest("Market price is stale. Please try again.");

            // 8. Calculate execution price
            decimal executionPrice =
                order.Side == "BUY" ? price.Ask : price.Bid;

            // 9. Create trade
            var trade = new TradeModel
            {
                Symbol = order.Symbol,
                Side = order.Side,
                Quantity = order.Quantity,
                Price = executionPrice,
                Timestamp = DateTime.UtcNow,
                Status = "Executed"
            };

            // 10. Save trade in database
            var savedTrade = await _tradeService.AddTradeAsync(trade);

            // 11. Return response
            return Ok(new
            {
                Success = true,
                Message = "Order executed successfully",
                Trade = savedTrade
            });
        }
       
    }
}