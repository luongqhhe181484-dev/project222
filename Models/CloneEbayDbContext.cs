using Microsoft.EntityFrameworkCore;

namespace SellerPlatform.Models;

/// <summary>
/// DbContext chuẩn ánh xạ 100% tới SQL Server Database: CloneEbayDB
/// </summary>
public class CloneEbayDbContext : DbContext
{
    public CloneEbayDbContext(DbContextOptions<CloneEbayDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<OrderTable> OrderTables => Set<OrderTable>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<ShippingInfo> ShippingInfos => Set<ShippingInfo>();
    public DbSet<OrderStatusChange> OrderStatusHistory => Set<OrderStatusChange>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<SystemFeedback> SystemFeedbacks => Set<SystemFeedback>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<SellerVerification> SellerVerifications => Set<SellerVerification>();
    public DbSet<BestOffer> BestOffers => Set<BestOffer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Ràng buộc UNIQUE cho email của User khớp với SQL Server
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Cấu hình bảng Message có 2 khóa ngoại cùng trỏ về bảng User (Sender & Receiver)
        modelBuilder.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.Receiver)
            .WithMany()
            .HasForeignKey(m => m.ReceiverId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        // Đánh Index hỗ trợ Dashboard và Danh sách sản phẩm tải nhanh khi có hàng trăm bản ghi
        modelBuilder.Entity<Product>().HasIndex(p => p.SellerId);
        modelBuilder.Entity<Inventory>().HasIndex(i => i.ProductId);
        modelBuilder.Entity<OrderItem>().HasIndex(oi => oi.ProductId);
        modelBuilder.Entity<OrderTable>().HasIndex(o => o.OrderDate);
        modelBuilder.Entity<Review>().HasIndex(r => r.ProductId);
        modelBuilder.Entity<Coupon>().HasIndex(c => c.ProductId);
        modelBuilder.Entity<ShippingInfo>().HasOne<User>().WithMany().HasForeignKey(s => s.SellerId);
        modelBuilder.Entity<ShippingInfo>().HasIndex(s => new { s.OrderId, s.SellerId })
            .HasDatabaseName("IX_ShippingInfo_OrderId_SellerId")
            .IsUnique().HasFilter("[orderId] IS NOT NULL AND [sellerId] IS NOT NULL");
        modelBuilder.Entity<OrderStatusChange>().HasIndex(h => new { h.OrderId, h.SellerId, h.ChangedAt });
        modelBuilder.Entity<ReturnRequest>().HasOne<User>().WithMany().HasForeignKey(r => r.SellerId);

        // Giữ nguyên quy tắc xóa khóa ngoại mặc định của SQL Server (tránh lỗi Multiple Cascade Paths)
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.ClientSetNull;
        }
    }
}

