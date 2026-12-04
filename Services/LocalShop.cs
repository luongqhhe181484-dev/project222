using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

public sealed class LocalShop(bool enabled, string connectionString, string root)
{
    public const string Email = "seed-tv3@example.invalid";
    public const string DemoPassword = "Seller@123";
    public bool Enabled => enabled;
    public bool Available(HttpContext ctx) => Enabled && ctx.Connection.RemoteIpAddress is { } ip &&
        IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    private readonly SemaphoreSlim gate = new(1);
    private bool ready;

    public async Task PrepareAsync(IPasswordHasher<User> hasher, ILogger logger)
    {
        await gate.WaitAsync();
        try
        {
            if (ready) return;
            var settings = new SqlConnectionStringBuilder(connectionString) { Pooling = false };
            if (!string.Equals(settings.InitialCatalog, "CloneEbayDB", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chọn Database=CloneEbayDB trong DefaultConnection.");
            logger.LogInformation("Chuẩn bị TV3 trên {Server}, database {Database}", settings.DataSource, settings.InitialCatalog);
            await using var db = new SqlConnection(settings.ConnectionString);
            await db.OpenAsync();
            await using var cmd = db.CreateCommand();
            cmd.CommandText = """
                DECLARE @r int;
                EXEC @r=sys.sp_getapplock @Resource='TV3-Setup-Original', @LockMode='Exclusive',
                    @LockOwner='Session', @LockTimeout=25000;
                IF @r<0 THROW 51003,N'Không lấy được khóa khởi tạo TV3.',1;
                IF OBJECT_ID('dbo.Product','U') IS NULL OR OBJECT_ID('dbo.User','U') IS NULL
                    THROW 51004,N'CloneEbayDB chưa có schema gốc Product/User.',1;
                SELECT CASE WHEN COL_LENGTH('dbo.Coupon','usedCount') IS NULL OR
                    OBJECT_ID('dbo.TV3SetStock','P') IS NULL OR OBJECT_ID('dbo.TV3PurchaseItem','P') IS NULL
                    THEN 1 ELSE 0 END;
                """;
            var folder = Path.Combine(root, "database", "TV3");
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 1)
                await Run(cmd, await File.ReadAllTextAsync(Path.Combine(folder, "TV3.sql")));
            cmd.CommandText = """
                SET XACT_ABORT ON;
                BEGIN TRAN;
                IF NOT EXISTS (SELECT 1 FROM dbo.[User] WITH(UPDLOCK,HOLDLOCK) WHERE email=@email)
                    INSERT dbo.[User](username,email,role,password)
                    VALUES(N'tv3_seed',@email,N'Seller',@hash);
                ELSE
                    UPDATE dbo.[User] SET password=@hash
                    WHERE email=@email AND username=N'tv3_seed' AND role=N'Seller' AND password IS NULL;
                COMMIT;
                """;
            cmd.Parameters.AddWithValue("@email", Email);
            cmd.Parameters.AddWithValue("@hash", hasher.HashPassword(new User(), DemoPassword));
            await cmd.ExecuteNonQueryAsync();
            cmd.Parameters.Clear();
            cmd.CommandText = """
                SELECT COUNT(*) FROM dbo.Product p JOIN dbo.[User] u ON p.sellerId=u.id
                WHERE u.email=@email AND p.description=N'TV3-SEED-01';
                """;
            cmd.Parameters.AddWithValue("@email", Email);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0)
            {
                cmd.Parameters.Clear();
                await Run(cmd, await File.ReadAllTextAsync(Path.Combine(folder, "TV3-local-stock.sql")));
            }
            ready = true;
        }
        finally { gate.Release(); }
    }

    private static async Task Run(SqlCommand cmd, string script)
    {
        foreach (var batch in Regex.Split(script, @"(?im)^[ \t]*GO[ \t]*\r?$"))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            cmd.CommandText = batch;
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
