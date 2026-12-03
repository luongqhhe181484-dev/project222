using SellerPlatform.Models;

namespace SellerPlatform.Services;

public interface IAccountService
{
    Task<User?> LoginAsync(string email, string password);
    Task<(bool Success, string? Error)> RegisterAsync(string username, string email, string password);
    Task<User?> GetByIdAsync(int id);
}
