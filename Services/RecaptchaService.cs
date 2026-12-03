using System.Text.Json;

namespace SellerPlatform.Services;

public class RecaptchaService : IRecaptchaService
{
    private readonly bool _enabled;
    private readonly string _secretKey;
    private readonly string _verifyUrl;
    private readonly HttpClient _httpClient;
    private readonly ILogger<RecaptchaService> _logger;

    public bool IsEnabled => _enabled;
    public string SiteKey { get; }

    public RecaptchaService(IConfiguration config, HttpClient httpClient, ILogger<RecaptchaService> logger)
    {
        _enabled    = config.GetValue("GoogleReCaptcha:Enabled", false);
        SiteKey     = config["GoogleReCaptcha:SiteKey"] ?? "";
        _secretKey  = config["GoogleReCaptcha:SecretKey"] ?? "";
        _verifyUrl  = config["GoogleReCaptcha:VerifyUrl"] ?? "https://www.google.com/recaptcha/api/siteverify";
        _httpClient = httpClient;
        _logger     = logger;
    }

    public async Task<bool> VerifyAsync(string? token)
    {
        if (!_enabled) return true;
        if (string.IsNullOrWhiteSpace(token)) return false;

        try
        {
            var response = await _httpClient.PostAsync(_verifyUrl, new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["secret"]   = _secretKey,
                    ["response"] = token
                }));

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            bool success = root.TryGetProperty("success", out var s) && s.GetBoolean();
            double score = root.TryGetProperty("score", out var sc) ? sc.GetDouble() : 0;

            if (!success || score < 0.5)
            {
                _logger.LogWarning("reCaptcha xác minh thất bại: success={Success} score={Score}", success, score);
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi reCaptcha verify API");
            return true; // fail-open: không block user khi service lỗi
        }
    }
}
