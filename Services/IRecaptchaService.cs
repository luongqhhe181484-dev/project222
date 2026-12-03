namespace SellerPlatform.Services;

public interface IRecaptchaService
{
    Task<bool> VerifyAsync(string? token);
    bool IsEnabled { get; }
    string SiteKey { get; }
}
