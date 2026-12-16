using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealTimeTradingPlatform.Services;
using RealTimeTradingPlatform.Models;

namespace RealTimeTradingPlatform.Controllers
{
    [Route("api/prices")]
    [ApiController]
    public class PriceController : ControllerBase
    {
        private readonly PriceService _priceService;

        public PriceController(PriceService priceService)
        {
            _priceService = priceService;
        }

        // GET: api/prices
        [HttpGet]
        public IActionResult GetAllPrices()
        {
            var prices = _priceService.GetAllPrices();

            return Ok(prices);
        }

        // GET: api/prices/BTC-USD
        [HttpGet("{symbol}")]
        public IActionResult GetPriceBySymbol(string symbol)
        {
            var price = _priceService.GetPriceBySymbol(symbol);

            if (price == null)
            {
                return NotFound(new
                {
                    Message = "Price not found"
                });
            }

            return Ok(price);
        }
        [HttpPost("test")]
        public async Task<IActionResult> TestLivePrice()
        {
            var price = new PriceModel
            {
                Symbol = "BTC-USD",
                Bid = 90000.50m,
                Ask = 90001.50m,
                Timestamp = DateTime.UtcNow
            };

            bool updated = await _priceService.UpdatePriceAsync(price);

            if (!updated)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Price was rejected by PriceService."
                });
            }

            // Verify that price is actually stored in memory
            var storedPrice = _priceService.GetPriceBySymbol("BTC-USD");

            return Ok(new
            {
                Success = true,
                Message = "Price successfully stored and broadcast.",
                Price = storedPrice
            });
        }

    }
}
