namespace RealTimeTradingPlatform.Services
{
    public class TradingConfigurationService
    {
        private readonly IConfiguration _configuration;

        public TradingConfigurationService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GetBaseUrl()
        {
            return _configuration["TradingApi:BaseUrl"] ?? "";
        }

        public string GetWebSocketUrl()
        {
            return _configuration["TradingApi:WebSocketUrl"] ?? "";
        }

    }
}
