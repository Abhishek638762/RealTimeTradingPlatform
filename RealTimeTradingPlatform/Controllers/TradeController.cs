using Microsoft.AspNetCore.Mvc;
using RealTimeTradingPlatform.Models;
using RealTimeTradingPlatform.Services;


namespace RealTimeTradingPlatform.Controllers
{
    [ApiController]
    [Route("api/trades")]
    public class TradeController : ControllerBase
    {
        private readonly TradeService _tradeService;

        public TradeController(TradeService tradeService)
        {
            _tradeService = tradeService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllTrades()
        {
            var trades = await _tradeService.GetAllTradesAsync();

            return Ok(trades);
        }

        [HttpPost("test")]
        public async Task<IActionResult> CreateTestTrade()
        {
            var trade = new TradeModel
            {
                Symbol = "BTC-USD",
                Side = "Buy",
                Quantity = 0.01m,
                Price = 90000m,
                Status = "Executed"
            };

            var savedTrade = await _tradeService.AddTradeAsync(trade);

            return Ok(savedTrade);
        }
    }
}