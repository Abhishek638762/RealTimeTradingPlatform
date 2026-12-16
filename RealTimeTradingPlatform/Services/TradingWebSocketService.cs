using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using RealTimeTradingPlatform.Models;

namespace RealTimeTradingPlatform.Services
{
    public class TradingWebSocketService
    {
        private readonly string _webSocketUrl;
        private readonly PriceService _priceService;
        private readonly ILogger<TradingWebSocketService> _logger;

        public TradingWebSocketService(
            IConfiguration configuration,
            PriceService priceService,
            ILogger<TradingWebSocketService> logger)
        {
            _webSocketUrl =
                configuration["ActTrader:WebSocketUrl"]
                ?? throw new InvalidOperationException(
                    "WebSocket URL is missing.");

            _priceService = priceService;
            _logger = logger;
        }

        // ======================================
        // START WEBSOCKET WITH AUTO RECONNECT
        // ======================================

        public async Task RunAsync(
            Func<CancellationToken, Task<string>> tokenProvider,
            CancellationToken cancellationToken)
        {
            int retryDelay = 2;

            while (!cancellationToken.IsCancellationRequested)
            {
                using var socket = new ClientWebSocket();

                try
                {
                    // USER AGENT HEADER
                    socket.Options.SetRequestHeader(
                        "User-Agent",
                        "RealTimeTradingPlatform/1.0");

                    socket.Options.KeepAliveInterval =
                        TimeSpan.FromSeconds(30);

                    // GET FRESH AUTHENTICATION TOKEN
                    string token = await tokenProvider(
                        cancellationToken);

                    if (string.IsNullOrWhiteSpace(token))
                    {
                        throw new InvalidOperationException(
                            "Authentication token is empty.");
                    }

                    // DEBUG LOGGING
                    _logger.LogInformation(
                        "Token received. Length: {Length}",
                        token.Length);

                    _logger.LogInformation(
                        "WebSocket endpoint: {Endpoint}",
                        _webSocketUrl);




                    // BUILD WEBSOCKET URL
                    string separator =
                        _webSocketUrl.Contains('?') ? "&" : "?";

                    string url =
                        $"{_webSocketUrl}{separator}token={Uri.EscapeDataString(token)}";

                    var websocketUri = new Uri(url);
                            _logger.LogInformation(
                        "WebSocket URI scheme: {Scheme}",
                        websocketUri.Scheme);
                    _logger.LogInformation(
    "Full WebSocket URI (token redacted): {Uri}",
    System.Text.RegularExpressions.Regex.Replace(
        websocketUri.ToString(),
        @"(?i)(token=)[^&]*",
        "$1***"));

                    _logger.LogInformation(
                        "WebSocket URI path: {Path}",
                        websocketUri.AbsolutePath);

                    _logger.LogInformation(
                        "Token query parameter present: {Present}",
                        websocketUri.Query.Contains("token="));

                    _logger.LogInformation(
                        "Token query parameter length: {Length}",
                        token.Length);

                    _logger.LogInformation(
                        "Connecting to ActTrader WebSocket: {Server}",
                        websocketUri.Authority);

                    // CONNECT
                    await socket.ConnectAsync(
                        websocketUri,
                        cancellationToken);

                    _logger.LogInformation(
                        "ActTrader WebSocket connected successfully.");

                    retryDelay = 2;

                    // SUBSCRIBE
                    await SubscribeAsync(
                        socket,
                        cancellationToken);

                    // RECEIVE LIVE PRICES
                    await ReceiveMessagesAsync(
                        socket,
                        cancellationToken);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                //catch (WebSocketException ex)
                //{
                //    _logger.LogError(
                //        ex,
                //        "ActTrader WebSocket handshake/connection failed. WebSocket state: {State}",
                //        socket.State);
                //}
                catch (WebSocketException ex)
                {
                    _logger.LogError(
                        ex,
                        "ActTrader WebSocket connection failed. State: {State}",
                        socket.State);

                    _logger.LogError(
                        "WebSocket Error Code: {ErrorCode}",
                        ex.WebSocketErrorCode);

                    _logger.LogError(
                        "WebSocket Error: {Message}",
                        ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "WebSocket connection failed.");
                }

                if (cancellationToken.IsCancellationRequested)
                    break;

                _logger.LogWarning(
                    "Reconnecting in {Delay} seconds.",
                    retryDelay);

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(retryDelay),
                        cancellationToken);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                retryDelay = Math.Min(
                    retryDelay * 2,
                    30);
            }

            _logger.LogInformation(
                "WebSocket service stopped.");
        }

        // ======================================
        // SUBSCRIBE TO INSTRUMENTS
        // ======================================

        private async Task SubscribeAsync(
            ClientWebSocket socket,
            CancellationToken cancellationToken)
        {
            var subscription = new
            {
                m = "subscribe",
                p = new[]
                {
                    "BTC-USD",
                    "GBPUSD",
                    "USDJPY"
                }
            };

            string message =
                JsonSerializer.Serialize(subscription);

            byte[] bytes =
                Encoding.UTF8.GetBytes(message);

            await socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                cancellationToken);

            _logger.LogInformation(
                "Subscription request sent for BTC-USD, GBPUSD, USDJPY.");
        }

        // ======================================
        // RECEIVE WEBSOCKET MESSAGES
        // ======================================

        public async Task ReceiveMessagesAsync(
            ClientWebSocket socket,
            CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[8192];

            while (
                socket.State == WebSocketState.Open &&
                !cancellationToken.IsCancellationRequested)
            {
                using var messageStream = new MemoryStream();

                WebSocketMessageType messageType;

                // HANDLE FRAGMENTED MESSAGES
                while (true)
                {
                    var result = await socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        cancellationToken);

                    messageType = result.MessageType;

                    if (messageType == WebSocketMessageType.Close)
                    {
                        _logger.LogWarning(
                            "WebSocket close received. Status: {Status}, Description: {Description}",
                            result.CloseStatus,
                            result.CloseStatusDescription);

                        return;
                    }

                    if (messageType == WebSocketMessageType.Text)
                    {
                        messageStream.Write(
                            buffer,
                            0,
                            result.Count);
                    }

                    if (result.EndOfMessage)
                        break;
                }

                // IGNORE BINARY MESSAGES
                if (messageType != WebSocketMessageType.Text)
                    continue;

                string message = Encoding.UTF8.GetString(
                    messageStream.ToArray());

                if (string.IsNullOrWhiteSpace(message))
                    continue;

                await ProcessMarketMessageAsync(message);
            }
        }

        // ======================================
        // PROCESS MARKET MESSAGE
        // ======================================

        private async Task ProcessMarketMessageAsync(
            string message)
        {
            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(message);

                bool priceFound = await ExtractPricesAsync(
                    document.RootElement);

                if (!priceFound)
                {
                    _logger.LogDebug(
                        "No supported ticker data found in message: {Message}",
                        message);
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Invalid JSON received from WebSocket.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Market message processing failed.");
            }
        }

        // ======================================
        // EXTRACT PRICE FROM JSON
        // ======================================

        private async Task<bool> ExtractPricesAsync(
            JsonElement element)
        {
            bool found = false;

            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    if (await ExtractPricesAsync(item))
                    {
                        found = true;
                    }
                }

                return found;
            }

            if (element.ValueKind != JsonValueKind.Object)
                return false;

            string? symbol = GetStringValue(
                element,
                "symbol",
                "instrument",
                "ticker",
                "m");

            decimal? bid = GetDecimalValue(
                element,
                "bid",
                "bidPrice");

            decimal? ask = GetDecimalValue(
                element,
                "ask",
                "askPrice");

            if (
                !string.IsNullOrWhiteSpace(symbol) &&
                bid.HasValue &&
                ask.HasValue)
            {
                var price = new PriceModel
                {
                    Symbol = symbol.Trim().ToUpperInvariant(),
                    Bid = bid.Value,
                    Ask = ask.Value,
                    Timestamp = GetTimestamp(element)
                };

                bool updated =
                    await _priceService.UpdatePriceAsync(price);

                if (updated)
                {
                    _logger.LogInformation(
                        "PRICE UPDATED: {Symbol} | Bid: {Bid} | Ask: {Ask}",
                        price.Symbol,
                        price.Bid,
                        price.Ask);
                }
                else
                {
                    _logger.LogDebug(
                        "Price rejected for {Symbol}.",
                        price.Symbol);
                }

                return true;
            }

            // HANDLE NESTED OBJECTS
            foreach (var property in element.EnumerateObject())
            {
                if (
                    property.Value.ValueKind == JsonValueKind.Object ||
                    property.Value.ValueKind == JsonValueKind.Array)
                {
                    if (await ExtractPricesAsync(property.Value))
                    {
                        found = true;
                    }
                }
            }

            return found;
        }

        // ======================================
        // GET STRING VALUE
        // ======================================

        private string? GetStringValue(
            JsonElement element,
            params string[] names)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (names.Any(name =>
                    string.Equals(
                        property.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    if (property.Value.ValueKind ==
                        JsonValueKind.String)
                    {
                        return property.Value.GetString();
                    }
                }
            }

            return null;
        }

        // ======================================
        // GET DECIMAL VALUE
        // ======================================

        private decimal? GetDecimalValue(
            JsonElement element,
            params string[] names)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (names.Any(name =>
                    string.Equals(
                        property.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    if (
                        property.Value.ValueKind == JsonValueKind.Number &&
                        property.Value.TryGetDecimal(out decimal number))
                    {
                        return number;
                    }

                    if (
                        property.Value.ValueKind == JsonValueKind.String &&
                        decimal.TryParse(
                            property.Value.GetString(),
                            NumberStyles.Any,
                            CultureInfo.InvariantCulture,
                            out decimal value))
                    {
                        return value;
                    }
                }
            }

            return null;
        }

        // ======================================
        // GET TIMESTAMP
        // ======================================

        private DateTime GetTimestamp(
            JsonElement element)
        {
            string? timestamp = GetStringValue(
                element,
                "timestamp",
                "time",
                "datetime");

            if (
                !string.IsNullOrWhiteSpace(timestamp) &&
                DateTime.TryParse(
                    timestamp,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal |
                    DateTimeStyles.AdjustToUniversal,
                    out DateTime parsed))
            {
                return parsed;
            }

            decimal? unixTime = GetDecimalValue(
                element,
                "timestamp",
                "time",
                "ts");

            if (unixTime.HasValue)
            {
                try
                {
                    long value = (long)unixTime.Value;

                    if (value > 100000000000)
                    {
                        return DateTimeOffset
                            .FromUnixTimeMilliseconds(value)
                            .UtcDateTime;
                    }

                    return DateTimeOffset
                        .FromUnixTimeSeconds(value)
                        .UtcDateTime;
                }
                catch (ArgumentOutOfRangeException)
                {
                    _logger.LogWarning(
                        "Invalid market timestamp received.");
                }
            }

            return DateTime.UtcNow;
        }
    }
}