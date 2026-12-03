using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using System.Security.Cryptography;

namespace SellerPlatform.Services;

public class AccountService : IAccountService
{
    private readonly CloneEbayDbContext _db;
    private readonly ILogger<AccountService> _logger;

    public AccountService(CloneEbayDbContext db, ILogger<AccountService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<User?> LoginAsync(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null) return null;
        if (!VerifyPassword(password, user.Password ?? string.Empty)) return null;
        return user;
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(string username, string email, string password)
    {
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return (false, "Email này đã được sử dụng.");

        var user = new User
        {
            Username = username,
            Email = email,
            Password = HashPassword(password),
            Role = "Seller"
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Seller mới đăng ký: {Email}", email);
        return (true, null);
    }

    public async Task<User?> GetByIdAsync(int id) =>
        await _db.Users.FindAsync(id);

    private static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    // Hỗ trợ cả password đã hash (salt.hash) lẫn plain-text (seed data dev)
    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length == 2)
        {
            try
            {
                var salt = Convert.FromBase64String(parts[0]);
                var expectedHash = Convert.FromBase64String(parts[1]);
                var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
                return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
            }
            catch { }
        }
        return string.Equals(password, stored, StringComparison.Ordinal);
    }
}
