using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Đồng bộ khóa mã hóa Cookie giữa nhiều bản sao Server khi chạy Load Balancing (Nginx / K8s)
var keysFolder = Path.Combine(builder.Environment.ContentRootPath, "keys");
Directory.CreateDirectory(keysFolder);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
    .SetApplicationName("SellerPlatform");

// 2. Kết nối SQL Server (CloneEbayDB) kèm cơ chế tự thử lại khi kết nối chập chờn
builder.Services.AddDbContextFactory<CloneEbayDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(maxRetryCount: 3)));

// 3. Đăng ký MVC, MemoryCache, Session & HttpClient
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 4. Xác thực đăng nhập bằng Cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// 5. Health Check phục vụ Nginx Load Balancing & Kubernetes Zero Downtime RollingUpdate
builder.Services.AddHealthChecks();

// 6. Cấu hình Rate Limiting chống quá tải & hạn chế spam đăng sản phẩm
var globalLimit = builder.Configuration.GetValue("RateLimiting:GlobalPermitLimitPerMinute", 60);
var createProductLimit = builder.Configuration.GetValue("RateLimiting:CreateProductPermitLimitPerMinute", 5);
var logLock = new SemaphoreSlim(1, 1);

async Task WriteAppLogAsync(string level, HttpContext ctx, string message, Exception? ex = null)
{
    var logDir = Path.Combine(builder.Environment.ContentRootPath, "logs");
    Directory.CreateDirectory(logDir);
    var logFile = Path.Combine(logDir, $"seller-errors-{DateTime.UtcNow:yyyyMMdd}.log");

    var entry = new
    {
        Timestamp = DateTime.UtcNow.ToString("O"),
        Level = level,
        TraceId = ctx.TraceIdentifier,
        Instance = Environment.MachineName,
        SellerId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Anonymous",
        Path = $"{ctx.Request.Method} {ctx.Request.Path}",
        Message = message,
        ErrorType = ex?.GetType().FullName,
        StackTrace = ex?.StackTrace
    };

    var line = JsonSerializer.Serialize(entry) + Environment.NewLine;
    await logLock.WaitAsync();
    try
    {
        await File.AppendAllTextAsync(logFile, line);
    }
    finally
    {
        logLock.Release();
    }
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Giới hạn tổng số request của mỗi người dùng/IP trong 1 phút
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
        return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = globalLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    // Chính sách riêng chống spam đăng sản phẩm (sử dụng bằng [EnableRateLimiting("create-product")])
    options.AddPolicy("create-product", httpContext =>
    {
        var sellerKey = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "anonymous-seller";

        return RateLimitPartition.GetFixedWindowLimiter(sellerKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = createProductLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        await WriteAppLogAsync(
            "WARNING",
            context.HttpContext,
            $"Từ chối request do vượt giới hạn tần suất tại {context.HttpContext.Request.Path}");

        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Bạn thao tác quá nhanh (vượt giới hạn cho phép). Vui lòng thử lại sau 1 phút.",
            cancellationToken);
    };
});

// 7. Đăng ký Services nghiệp vụ
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<StoreService>();
builder.Services.AddScoped<CouponService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<DisputeService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<EscrowService>();
builder.Services.AddScoped<BestOfferService>();
builder.Services.AddScoped<AuctionService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddHostedService<CancellationExpiryService>();
builder.Services.AddScoped<ProductService>();

var app = builder.Build();

// Tự động kiểm tra và Seed tài khoản mẫu (mật khẩu đã Hash PBKDF2) vào CSDL khi khởi động
await DbSeeder.SeedUsersAsync(app.Services, app.Logger);

// Đính kèm tên máy chủ xử lý vào Header để kiểm chứng Load Balancing (Nginx / K8s)
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Served-By"] = Environment.MachineName;
        return Task.CompletedTask;
    });
    await next();
});

// Bắt và ghi Log chi tiết mọi lỗi phát sinh vào thư mục logs/ theo TraceId
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "[TraceId={TraceId}] {Message}", context.TraceIdentifier, ex.Message);
        await WriteAppLogAsync("ERROR", context, ex.Message, ex);

        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                error = "Đã xảy ra lỗi hệ thống khi xử lý yêu cầu.",
                traceId = context.TraceIdentifier
            }));
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(
            $"Đã xảy ra sự cố hệ thống. Mã tra cứu hỗ trợ (TraceId): {context.TraceIdentifier}");
    }
});

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Endpoint kiểm tra sức khỏe & Load Balancing phục vụ Kubernetes Zero Downtime và Nginx
app.MapHealthChecks("/health");
app.MapGet("/api/server-info", () => Results.Ok(new
{
    status = "OK",
    instance = Environment.MachineName,
    timestamp = DateTime.Now
}));

// Đường dẫn mở rộng cho Gian hàng riêng của từng Seller: /store/{id}
app.MapControllerRoute(
    name: "public-store",
    pattern: "store/{id:int}",
    defaults: new { controller = "Store", action = "PublicStore" });

// Đường dẫn MVC mặc định: / vào Home/Index (chưa đăng nhập sẽ tự chuyển sang Account/Login),
// đồng thời /Dashboard, /Product, /Order... tự trỏ về action Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
