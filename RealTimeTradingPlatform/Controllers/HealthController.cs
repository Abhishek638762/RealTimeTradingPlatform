using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RealTimeTradingPlatform.Data;

namespace RealTimeTradingPlatform.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly TradingDbContext _context;

        public HealthController(TradingDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetHealth()
        {
            bool databaseConnected =
                await _context.Database.CanConnectAsync();

            return Ok(new
            {
                Application = "Running",
                Database = databaseConnected ? "Connected" : "Disconnected",
                Timestamp = DateTime.UtcNow
            });
        }
    }
}
