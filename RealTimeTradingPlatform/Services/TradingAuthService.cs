
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RealTimeTradingPlatform.Services
{
    public class TradingAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TradingAuthService> _logger;

        private static int _ncCounter = 0;

        public TradingAuthService(
     IHttpClientFactory factory,
     IConfiguration configuration,
     ILogger<TradingAuthService> logger)
        {
            _httpClient = factory.CreateClient("TradingAPI");

            _configuration = configuration;

            _logger = logger;

            // Explicit User-Agent header
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "RealTimeTradingPlatform/1.0"
            );

            _httpClient.DefaultRequestHeaders.Accept.ParseAdd(
                "application/json"
            );
        }
        // MD5 Hash
        private static string MD5Hash(string input)
        {
            byte[] bytes = MD5.HashData(
                Encoding.UTF8.GetBytes(input));

            return Convert.ToHexString(bytes)
                .ToLowerInvariant();
        }

        // Read Digest challenge values
        private static string GetDigestValue(
            string challenge,
            string key)
        {
            var match = Regex.Match(
                challenge,
                $@"(?:^|,)\s*{Regex.Escape(key)}\s*=\s*(?:""([^""]*)""|([^,\s]+))",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return string.Empty;

            return match.Groups[1].Success
                ? match.Groups[1].Value
                : match.Groups[2].Value;
        }

        // Generate Access Token
        public async Task<string> GetTokenAsync()
        {
            string username =
                _configuration["ActTrader:Username"] ?? "";

            string password =
                _configuration["ActTrader:Password"] ?? "";

            string baseUrl =
                _configuration["ActTrader:BaseUrl"] ?? "";

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "ActTrader username or password is missing.");
            }

            if (!Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var apiBaseUri))
            {
                throw new InvalidOperationException(
                    "Invalid ActTrader BaseUrl.");
            }

            _logger.LogInformation(
                "Starting ActTrader authentication. Server: {Server}",
                apiBaseUri.Authority);

            // Authentication endpoint
            string endpoint = "auth/token";

            // Build complete request URI
            var requestUri = new Uri(apiBaseUri, endpoint);

            // Exact URI used for Digest authentication
            string digestUri = requestUri.PathAndQuery;

            // STEP 1: Get Digest Challenge
            using var challengeRequest = new HttpRequestMessage(
    HttpMethod.Get,
    requestUri
);

            challengeRequest.Headers.UserAgent.ParseAdd(
                "RealTimeTradingPlatform/1.0"
            );

            challengeRequest.Headers.Accept.ParseAdd(
                "application/json"
            );

            using var challengeResponse =
                await _httpClient.SendAsync(challengeRequest);
            if (challengeResponse.StatusCode !=
                HttpStatusCode.Unauthorized)
            {
                string body = await challengeResponse.Content
                    .ReadAsStringAsync();

                throw new Exception(
                    $"Expected HTTP 401 Digest challenge. " +
                    $"Received {(int)challengeResponse.StatusCode}. " +
                    $"Response: {body}");
            }

            // STEP 2: Read WWW-Authenticate Header
            var digestChallenge =
                challengeResponse.Headers.WwwAuthenticate
                    .FirstOrDefault(x =>
                        x.Scheme.Equals(
                            "Digest",
                            StringComparison.OrdinalIgnoreCase));

            if (digestChallenge == null)
            {
                throw new Exception(
                    "Server did not provide a Digest authentication challenge.");
            }

            string challenge =
                digestChallenge.Parameter ?? "";

            _logger.LogInformation(
                "Digest challenge received from ActTrader.");

            // STEP 3: Extract Challenge Values
            string realm =
                GetDigestValue(challenge, "realm");

            string nonce =
                GetDigestValue(challenge, "nonce");

            string qopValue =
                GetDigestValue(challenge, "qop");

            string algorithm =
                GetDigestValue(challenge, "algorithm");

            string opaque =
                GetDigestValue(challenge, "opaque");

            if (string.IsNullOrWhiteSpace(realm) ||
                string.IsNullOrWhiteSpace(nonce))
            {
                throw new Exception(
                    "Invalid Digest challenge: realm or nonce missing.");
            }

            // STEP 4: Validate Algorithm
            if (string.IsNullOrWhiteSpace(algorithm))
            {
                algorithm = "MD5";
            }

            if (!algorithm.Equals(
                "MD5",
                StringComparison.OrdinalIgnoreCase) &&
                !algorithm.Equals(
                "MD5-sess",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException(
                    $"Unsupported Digest algorithm: {algorithm}");
            }

            // STEP 5: Select QOP
            string qop = "";

            if (!string.IsNullOrWhiteSpace(qopValue))
            {
                var supportedQops = qopValue
                    .Split(',')
                    .Select(x => x.Trim().Trim('"'));

                qop = supportedQops.FirstOrDefault(
                    x => x.Equals(
                        "auth",
                        StringComparison.OrdinalIgnoreCase))
                    ?? "";

                if (string.IsNullOrEmpty(qop))
                {
                    throw new NotSupportedException(
                        $"Server does not support qop=auth. " +
                        $"Available qop: {qopValue}");
                }
            }

            // STEP 6: Generate Nonce Count and CNonce
            string nc = Interlocked.Increment(
                ref _ncCounter).ToString("X8");

            string cnonce = Guid.NewGuid()
                .ToString("N");

            // STEP 7: Calculate HA1
            string ha1 = MD5Hash(
                $"{username}:{realm}:{password}");

            if (algorithm.Equals(
                "MD5-sess",
                StringComparison.OrdinalIgnoreCase))
            {
                ha1 = MD5Hash(
                    $"{ha1}:{nonce}:{cnonce}");
            }

            // STEP 8: Calculate HA2
            string ha2 = MD5Hash(
                $"GET:{digestUri}");

            // STEP 9: Calculate Response Hash
            string responseHash;

            if (!string.IsNullOrEmpty(qop))
            {
                responseHash = MD5Hash(
                    $"{ha1}:{nonce}:{nc}:{cnonce}:{qop}:{ha2}");
            }
            else
            {
                responseHash = MD5Hash(
                    $"{ha1}:{nonce}:{ha2}");
            }

            // STEP 10: Generate Authorization Header
            string authorization =
                $"Digest username=\"{username}\"," +
                $" realm=\"{realm}\"," +
                $" nonce=\"{nonce}\"," +
                $" uri=\"{digestUri}\"," +
                $" response=\"{responseHash}\"," +
                $" algorithm={algorithm}";

            if (!string.IsNullOrEmpty(qop))
            {
                authorization +=
                    $", qop={qop}" +
                    $", nc={nc}" +
                    $", cnonce=\"{cnonce}\"";
            }

            if (!string.IsNullOrEmpty(opaque))
            {
                authorization +=
                    $", opaque=\"{opaque}\"";
            }

            // STEP 11: Send Authentication Request
            using var request = new HttpRequestMessage(
      HttpMethod.Get,
      requestUri
  );

            request.Headers.UserAgent.ParseAdd(
                "RealTimeTradingPlatform/1.0"
            );

            request.Headers.Accept.ParseAdd(
                "application/json"
            );

            request.Headers.TryAddWithoutValidation(
                "Authorization",
                authorization);

            using var tokenResponse =
                await _httpClient.SendAsync(request);

            string responseBody =
                await tokenResponse.Content.ReadAsStringAsync();

            _logger.LogInformation(
                "ActTrader authentication response: {StatusCode}",
                (int)tokenResponse.StatusCode);

            // STEP 12: Handle Errors
            if (!tokenResponse.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "ActTrader authentication failed. Status: {StatusCode}",
                    (int)tokenResponse.StatusCode);

                throw new Exception(
                    $"Authentication Failed.\n" +
                    $"Status: {(int)tokenResponse.StatusCode}\n" +
                    $"Response: {responseBody}");
            }

            // STEP 13: Extract and Validate Token

            using JsonDocument document =
                JsonDocument.Parse(responseBody);

            var root = document.RootElement;

            // Validate success flag
            if (!root.TryGetProperty("success", out var success) ||
                success.ValueKind != JsonValueKind.True)
            {
                throw new Exception(
                    "ActTrader authentication response indicates failure.");
            }

            // Validate message
            if (root.TryGetProperty("message", out var message))
            {
                _logger.LogInformation(
                    "Authentication message: {Message}",
                    message.ToString());
            }

            // Extract result
            if (!root.TryGetProperty("result", out var result))
            {
                throw new Exception(
                    "ActTrader response does not contain result.");
            }

            string? token = result.ValueKind switch
            {
                JsonValueKind.String => result.GetString(),

                JsonValueKind.Object when
                    result.TryGetProperty("token", out var tokenElement)
                    => tokenElement.GetString(),

                _ => null
            };

            // Validate token
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new Exception(
                    "ActTrader returned an empty access token.");
            }

            _logger.LogInformation(
                "Authentication successful. Token received. Length: {Length}",
                token.Length);

            return token;
        }
    }
}
