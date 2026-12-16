using Microsoft.AspNetCore.Mvc;
using RealTimeTradingPlatform.Services;

namespace RealTimeTradingPlatform.Controllers
{
    [ApiController]
    [Route("api/positions")]
    public class PositionController : ControllerBase
    {
        private readonly PositionService _positionService;

        public PositionController(PositionService positionService)
        {
            _positionService = positionService;
        }

        [HttpGet]
        public async Task<IActionResult> GetPositions()
        {
            var positions = await _positionService.GetPositionsAsync();

            return Ok(positions);
        }
    }
}