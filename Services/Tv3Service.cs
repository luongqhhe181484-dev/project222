using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

public sealed record StockRow(int Id, string? Title, int Quantity);
public sealed record PurchaseResult(string Result, decimal DiscountPercent);

public class Tv3Service(CloneEbayDbContext db)
{
    public IQueryable<Product> Products(int seller) =>
        db.Products.AsNoTracking().Where(p => p.SellerId == seller).OrderBy(p => p.Id);

    public Task<List<StockRow>> Stock(int seller) =>
        Products(seller).Select(p => new StockRow(p.Id, p.Title,
            p.Inventories.Select(i => i.Quantity).FirstOrDefault() ?? 0)).ToListAsync();

    public Task<List<Coupon>> Coupons(int seller) =>
        db.Coupons.AsNoTracking().Include(c => c.Product).Where(c => c.Product!.SellerId == seller)
            .OrderByDescending(c => c.Id).ToListAsync();

    public async Task<string> SetStock(int seller, int product, int expected, int quantity)
    {
        var rows = await db.Database.SqlQuery<string>(
            $"EXEC dbo.TV3SetStock {seller}, {product}, {expected}, {quantity}").ToListAsync();
        return rows.Single();
    }

    public async Task<string> CreateCoupon(int seller, Coupon coupon)
    {
        try
        {
            var count = await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.Coupon(productId,code,discountPercent,startDate,endDate,maxUsage)
                SELECT id,{coupon.Code},{coupon.DiscountPercent},{coupon.StartDate},{coupon.EndDate},{coupon.MaxUsage}
                FROM dbo.Product WHERE id={coupon.ProductId} AND sellerId={seller}
                """);
            return count == 1 ? "OK" : "NOT_OWNED";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return "DUPLICATE";
        }
    }

    public async Task<PurchaseResult> Purchase(Guid request, int product, int quantity, string? code)
    {
        if (code?.Length > 50) return new("INVALID", 0);
        var rows = await db.Database.SqlQuery<PurchaseResult>(
            $"EXEC dbo.TV3PurchaseItem {request}, {product}, {quantity}, {code}").ToListAsync();
        return rows.Single();
    }
}
