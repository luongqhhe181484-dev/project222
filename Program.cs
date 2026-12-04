using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.Services;

var builder = WebApplication.CreateBuilder(args);

var keysFolder = Path.Combine(builder.Environment.ContentRootPath, "keys");
Directory.CreateDirectory(keysFolder);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
    .SetApplicationName("SellerPlatform");

builder.Services.AddDbContextFactory<CloneEbayDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(maxRetryCount: 3)));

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

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddHealthChecks();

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
        Timestamp = DateTime.UtcNow.ToString("O"), Level = level, TraceId = ctx.TraceIdentifier,
        Instance = Environment.MachineName,
        SellerId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Anonymous",
        Path = $"{ctx.Request.Method} {ctx.Request.Path}", Message = message,
        ErrorType = ex?.GetType().FullName, StackTrace = ex?.StackTrace
    };
    var line = JsonSerializer.Serialize(entry) + Environment.NewLine;
    await logLock.WaitAsync();
    try { await File.AppendAllTextAsync(logFile, line); }
    finally { logLock.Release(); }
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
        return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
        { PermitLimit = globalLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    });
    options.AddPolicy("create-product", httpContext =>
    {
        var sellerKey = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous-seller";
        return RateLimitPartition.GetFixedWindowLimiter(sellerKey, _ => new FixedWindowRateLimiterOptions
        { PermitLimit = createProductLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    });
    options.OnRejected = async (context, cancellationToken) =>
    {

        await WriteAppLogAsync("WARNING", context.HttpContext,
            $"Từ chối request do vượt giới hạn tần suất tại {context.HttpContext.Request.Path}");
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Bạn thao tác quá nhanh. Vui lòng thử lại sau 1 phút.", cancellationToken);
    };
});

// 7. Đăng ký Services nghiệp vụ
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<StoreService>();
builder.Services.AddScoped<DisputeService>();

builder.Services.AddScoped<CouponService>();

builder.Services.AddScoped<OrderService>();

builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<DashboardService>();

builder.Services.AddScoped<InventoryService>();

builder.Services.AddScoped<ReviewService>();

builder.Services.AddScoped<ProductService>();

var app = builder.Build();
await DbSeeder.SeedUsersAsync(app.Services, app.Logger);

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() => { context.Response.Headers["X-Served-By"] = Environment.MachineName; return Task.CompletedTask; });
    await next();
});

app.Use(async (context, next) =>
{
    try { await next(); }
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
                error = "Đã xảy ra lỗi hệ thống.",
                traceId = context.TraceIdentifier
            }));
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(
            $"Đã xảy ra sự cố hệ thống. TraceId: {context.TraceIdentifier}");
    }
});

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.MapGet("/api/server-info", () => Results.Ok(new
{
    status = "OK",
    instance = Environment.MachineName,
    timestamp = DateTime.Now
}));

app.MapControllerRoute(
    name: "public-store",
    pattern: "store/{id:int}",
    defaults: new { controller = "Store", action = "PublicStore" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
