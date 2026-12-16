using Microsoft.AspNetCore.Mvc;
using RealTimeTradingPlatform.Services;

namespace RealTimeTradingPlatform.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly TradingAuthService _authService;

        public AuthController(TradingAuthService authService)
        {
            _authService = authService;
        }
        [HttpGet("token")]
        public async Task<IActionResult> GetToken()
        {
            var token = await _authService.GetTokenAsync();

            return Ok(new
            {
                Success = true,
                Message = "Authentication successful",
                TokenReceived = !string.IsNullOrEmpty(token)
            });
        }
    }
}