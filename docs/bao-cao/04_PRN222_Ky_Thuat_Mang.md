# Báo Cáo Kỹ Thuật Mạng — PRN222

> **Dự án:** SellerHub  
> **Môn học:** PRN222 — Network Programming  
> **Ngày cập nhật:** 2026-12-16

---

## 1. Tổng Quan Kỹ Thuật Mạng Đã Áp Dụng

Dự án SellerHub áp dụng nhiều kỹ thuật lập trình mạng theo chuẩn ASP.NET Core 9, trải dài từ tầng HTTP cơ bản đến triển khai phân tán (Kubernetes).

---

## 2. HTTP & ASP.NET Core MVC

### 2.1 HTTP Request Pipeline (Middleware)

```
Request → StaticFiles → Routing → Session → RateLimiter → Authentication → Authorization → Controller
```

**Triển khai trong `Program.cs`:**
```csharp
app.UseStaticFiles();     // Phục vụ file tĩnh (CSS, JS, Images)
app.UseRouting();         // Định tuyến URL → Controller/Action
app.UseSession();         // Kích hoạt Session
app.UseRateLimiter();     // Giới hạn tần suất request
app.UseAuthentication();  // Xác thực (Cookie Auth)
app.UseAuthorization();   // Phân quyền (Role-based)
```

> **Lưu ý thứ tự:** `UseAuthentication` phải đứng trước `UseAuthorization`. Session phải đứng trước Controller để session có thể dùng trong action.

### 2.2 Custom Middleware

**Middleware 1 — X-Served-By Header:**
```csharp
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Served-By"] = Environment.MachineName;
        return Task.CompletedTask;
    });
    await next();
});
```
Thêm tên máy chủ vào HTTP response header để kiểm chứng Load Balancing.

**Middleware 2 — Global Error Handler:**
```csharp
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception ex)
    {
        // Ghi log JSON với TraceId, SellerId, Path, StackTrace
        await WriteAppLogAsync("ERROR", context, ex.Message, ex);
        // API → JSON error; MVC → plain text với TraceId
    }
});
```

### 2.3 REST Endpoint

```csharp
// Health Check cho Kubernetes/Nginx
app.MapHealthChecks("/health");

// Server Info API
app.MapGet("/api/server-info", () => Results.Ok(new {
    status = "OK",
    instance = Environment.MachineName,
    timestamp = DateTime.Now
}));
```

### 2.4 URL Routing

```csharp
// Custom route: Public Store
app.MapControllerRoute(
    name: "public-store",
    pattern: "store/{id:int}",
    defaults: new { controller = "Store", action = "PublicStore" });

// Default MVC route → trỏ về Login
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");
```

---

## 3. Cookie Authentication

**Cấu hình (`Program.cs`):**
```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);  // Cookie sống 8h
    });
```

**Luồng đăng nhập (`AccountController.cs`):**
1. Nhận POST form (identifier + password)
2. `AuthService.AuthenticateAsync()` → xác thực → trả về `User`
3. Tạo `ClaimsPrincipal` với các Claims: NameIdentifier, Name, Email, Role
4. `HttpContext.SignInAsync()` → trình duyệt lưu Cookie

**Luồng đăng xuất:**
```csharp
await HttpContext.SignOutAsync();
```

**Phân quyền Controller:**
```csharp
[Authorize]                     // Yêu cầu đăng nhập
[Authorize(Roles = "VerifiedSeller")]  // Yêu cầu role cụ thể
```

> **Khác với JWT:** Cookie Auth lưu state server-side (session), phù hợp với ứng dụng MVC truyền thống. JWT stateless hơn, phù hợp API.

---

## 4. Session

**Cấu hình:**
```csharp
builder.Services.AddDistributedMemoryCache();  // Backend lưu session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);  // Session idle 4h
    options.Cookie.HttpOnly = true;               // Chống XSS
    options.Cookie.IsEssential = true;            // GDPR: luôn gửi dù chưa consent
});
```

**Sử dụng trong Controller:**
```csharp
HttpContext.Session.SetString("CartItems", json);
var items = HttpContext.Session.GetString("CartItems");
```

> **Session vs Cookie:** Session lưu dữ liệu server-side (chỉ gửi ID qua Cookie). Cookie lưu trực tiếp client-side. Session phù hợp dữ liệu nhạy cảm như giỏ hàng.

---

## 5. Rate Limiting — Chống DDoS & Spam

**Triển khai (`Program.cs`):**

```csharp
builder.Services.AddRateLimiter(options =>
{
    // Global: 60 request/phút/IP
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
        return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0      // Từ chối ngay, không xếp hàng
        });
    });

    // Chính sách riêng: 5 lần tạo sản phẩm/phút/seller
    options.AddPolicy("create-product", httpContext =>
    {
        var sellerKey = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(sellerKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1)
        });
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});
```

**Áp dụng trong Controller:**
```csharp
[EnableRateLimiting("create-product")]
public async Task<IActionResult> Create(ProductCreateViewModel vm) { ... }
```

**Các loại Rate Limiter trong .NET 7+:**
| Loại | Đặc điểm | Dùng khi |
|------|----------|---------|
| `FixedWindow` | Đếm trong cửa sổ cố định | Đơn giản, chống spam |
| `SlidingWindow` | Cửa sổ trượt mịn hơn | Tránh burst ở cuối window |
| `TokenBucket` | Tích lũy token theo thời gian | Cho phép burst ngắn |
| `Concurrency` | Giới hạn số request đồng thời | Bảo vệ resource-intensive API |

---

## 6. Data Protection — Bảo Mật Cookie Key

**Vấn đề:** Khi chạy nhiều instance (Kubernetes 3 replicas), mỗi instance có key mã hóa cookie riêng → user đăng nhập pod A, request đến pod B sẽ bị logout.

**Giải pháp:**
```csharp
var keysFolder = Path.Combine(builder.Environment.ContentRootPath, "keys");
Directory.CreateDirectory(keysFolder);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
    .SetApplicationName("SellerPlatform");  // Tên app = tên key ring
```

Keys được lưu vào thư mục `keys/` → mount shared volume trong K8s → tất cả pod dùng chung key → Cookie từ pod nào cũng valid.

---

## 7. Health Check

```csharp
builder.Services.AddHealthChecks();
app.MapHealthChecks("/health");
```

**Kubernetes dùng để:**
- **Liveness probe**: pod crash → K8s restart pod
- **Readiness probe**: pod chưa ready → K8s không route traffic vào

**Nginx Load Balancer dùng để:**
- Loại pod không healthy ra khỏi upstream pool

**Response:**
```
GET /health → 200 OK "Healthy"
```

---

## 8. Background Service (IHostedService)

**`CancellationExpiryService.cs`:**
```csharp
public sealed class CancellationExpiryService(IServiceScopeFactory scopes,
    ILogger<CancellationExpiryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            // Mỗi 5 phút: kiểm tra yêu cầu hủy đơn quá 3 ngày → tự xử lý
            await using var scope = scopes.CreateAsyncScope();
            var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
            // ... tìm và xử lý
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
```

**Đăng ký:**
```csharp
builder.Services.AddHostedService<CancellationExpiryService>();
```

**Lưu ý quan trọng:**
- Background service là **Singleton** (sống suốt vòng đời app)
- Không thể inject **Scoped** service trực tiếp → phải dùng `IServiceScopeFactory`
- `PeriodicTimer` hỗ trợ `CancellationToken` → graceful shutdown

---

## 9. Dependency Injection (DI)

```csharp
// Scoped: tạo mới mỗi HTTP request
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<OrderService>();
// ... 11 services khác

// Scoped factory: cho DbContext
builder.Services.AddDbContextFactory<CloneEbayDbContext>(options => ...);

// Hosted (Singleton):
builder.Services.AddHostedService<CancellationExpiryService>();
```

**3 vòng đời DI:**
| Lifetime | Mô tả | Dùng khi |
|---------|-------|---------|
| `Singleton` | 1 instance toàn app | Cache, Config, Background Service |
| `Scoped` | 1 instance / HTTP request | Business Service, DbContext |
| `Transient` | Tạo mới mỗi lần inject | Stateless utility |

---

## 10. Webhook — Nhận Sự Kiện Vận Chuyển

**`ShippingEventsController.cs`:**
```csharp
[HttpPost("/api/shipping-events")]
public async Task<IActionResult> Receive([FromBody] ShippingEventDto dto)
{
    // Nhận HTTP POST từ đơn vị vận chuyển (GHN, GHTK...)
    // Cập nhật trạng thái kiện hàng trong DB
}
```

Đây là pattern **Webhook**: server bên ngoài chủ động gửi HTTP POST về ứng dụng khi có sự kiện (thay vì polling liên tục).

---

## 11. EF Core — Entity Framework Core 9

```csharp
// Factory pattern để hỗ trợ cả Scoped và non-Scoped (BackgroundService)
builder.Services.AddDbContextFactory<CloneEbayDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions => sqlOptions.EnableRetryOnFailure(maxRetryCount: 3)));
```

**`EnableRetryOnFailure(3)`**: tự động thử lại khi SQL Server tạm thời không kết nối được (mạng chập chờn, pod restart).

---

## 12. Thread Safety

**SemaphoreSlim trong Log Writer:**
```csharp
var logLock = new SemaphoreSlim(1, 1);  // 1 thread tại 1 thời điểm

await logLock.WaitAsync();
try
{
    await File.AppendAllTextAsync(logFile, line);
}
finally
{
    logLock.Release();
}
```

Khi nhiều request đồng thời gây lỗi → nhiều thread cùng ghi log → `SemaphoreSlim` đảm bảo chỉ 1 thread ghi tại một thời điểm, tránh corrupt file.

---

## 13. Password Security — PBKDF2

```csharp
var _passwordHasher = new PasswordHasher<User>();

// Hash khi đăng ký
string hashed = _passwordHasher.HashPassword(user, plainPassword);

// Verify khi đăng nhập
var result = _passwordHasher.VerifyHashedPassword(user, hashedPassword, plainPassword);
// result: Success | Failed | SuccessRehashNeeded
```

**PBKDF2** (Password-Based Key Derivation Function 2):
- Salt ngẫu nhiên mỗi lần hash → cùng mật khẩu → hash khác nhau
- HMAC-SHA512 + 100,000 iterations → chống brute-force
- `SuccessRehashNeeded`: tự động nâng cấp iterations khi đăng nhập (password migration)

---

## 14. Load Balancing & Kubernetes

**`k8s/deployment.yaml`:**
```yaml
spec:
  replicas: 3                    # 3 pod song song
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxUnavailable: 0          # Không pod nào tắt trước khi pod mới ready
      maxSurge: 1                # Tạm thời chạy 4 pod trong lúc deploy
  minReadySeconds: 10            # Pod phải stable 10s trước khi rolling tiếp
```

**Zero Downtime Deploy:**
```
Pod1 (v1) ──running──────────────────── terminated
Pod2 (v1) ──running────── terminated
Pod3 (v1) ──running─────────────────── terminated
Pod4 (v2)              started──ready──running
Pod5 (v2)                       started──ready──running
Pod6 (v2)                                started──ready──running
```

---

## 15. Tổng Kết Kỹ Thuật PRN222

| STT | Kỹ thuật | Điểm nổi bật trong dự án |
|-----|----------|--------------------------|
| 1 | HTTP Middleware Pipeline | 2 custom middleware, đúng thứ tự |
| 2 | Cookie Authentication | Multi-method login, role-based |
| 3 | Session Management | 4h idle timeout, HttpOnly |
| 4 | Rate Limiting | FixedWindow, per-IP + per-Seller |
| 5 | Background Service | PeriodicTimer, IServiceScopeFactory |
| 6 | Webhook | ShippingEvents receiver |
| 7 | Health Check | K8s liveness/readiness |
| 8 | Data Protection | Shared key ring, multi-instance |
| 9 | Load Balancing | K8s 3 replicas, Rolling Update |
| 10 | Thread Safety | SemaphoreSlim cho file logging |
| 11 | Password Security | PBKDF2 + auto-rehash migration |
| 12 | Dependency Injection | Scoped/Singleton, Factory pattern |
| 13 | EF Core | RetryOnFailure, DbContextFactory |
| 14 | Async/Await | Toàn bộ I/O không blocking |
| 15 | REST API | JSON endpoints, Minimal API |

> **SignalR / WebSocket:** Dự án hiện chưa sử dụng. Có thể mở rộng cho real-time bid updates trong Auction.

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
