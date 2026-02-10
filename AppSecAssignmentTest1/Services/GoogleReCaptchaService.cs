using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AppSecAssignmentTest1.Services
{
    public class GoogleReCaptchaService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<GoogleReCaptchaService> _logger;
        private readonly string _secret;

        public GoogleReCaptchaService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<GoogleReCaptchaService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
            _secret = _configuration["GoogleReCaptcha:SecretKey"] ?? string.Empty;
        }

        public async Task<(bool Success, double Score, string Action, IEnumerable<string> ErrorCodes)> VerifyTokenAsync(
            string token,
            string expectedAction,
            double minimumScore = 0.5)
        {
            if (string.IsNullOrWhiteSpace(_secret))
            {
                _logger.LogWarning("Google reCAPTCHA secret is not configured.");
                return (false, 0, null, new[] { "missing-secret" });
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                return (false, 0, null, new[] { "missing-input-response" });
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string,string>("secret", _secret),
                    new KeyValuePair<string,string>("response", token)
                });

                using var response = await client.PostAsync("https://www.google.com/recaptcha/api/siteverify", content);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("reCAPTCHA verification HTTP error: {StatusCode}", response.StatusCode);
                    return (false, 0, null, new[] { "request-failed" });
                }

                var payload = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<ReCaptchaResponse>(payload, options);

                if (result == null)
                {
                    _logger.LogWarning("reCAPTCHA returned an empty/invalid response.");
                    return (false, 0, null, new[] { "invalid-response" });
                }

                var errorCodes = result.ErrorCodes ?? Enumerable.Empty<string>();
                var success = result.Success && result.Score >= minimumScore && (string.IsNullOrEmpty(expectedAction) || result.Action == expectedAction);

                _logger.LogDebug("reCAPTCHA result: success={Success}, score={Score}, action={Action}", result.Success, result.Score, result.Action);

                return (success, result.Score, result.Action, errorCodes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while verifying reCAPTCHA token.");
                return (false, 0, null, new[] { "exception" });
            }
        }

        private class ReCaptchaResponse
        {
            public bool Success { get; set; }
            public double Score { get; set; }
            public string Action { get; set; } = string.Empty;
            public string ChallengeTs { get; set; } = string.Empty;
            public string Hostname { get; set; } = string.Empty;
            public List<string>? ErrorCodes { get; set; }
        }
    }
}