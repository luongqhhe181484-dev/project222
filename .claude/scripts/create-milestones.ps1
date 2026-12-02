# Script tạo GitHub Milestones cho SellerHub
# Chạy: .\.claude\scripts\create-milestones.ps1 -Token "ghp_xxx..."

param(
    [Parameter(Mandatory=$true)]
    [string]$Token
)

$OWNER = "luongqhhe181484-dev"
$REPO  = "project222"
$BASE  = "https://api.github.com/repos/$OWNER/$REPO/milestones"

$headers = @{
    "Authorization" = "Bearer $Token"
    "Accept"        = "application/vnd.github+json"
    "X-GitHub-Api-Version" = "2022-11-28"
}

$milestones = @(
    @{
        title       = "M1 – Auth & Store Setup"
        description = "Đăng nhập, chuyển đổi sang chế độ bán hàng, cập nhật hồ sơ cửa hàng (tên, banner, mô tả), xác minh seller."
        due_on      = "2026-12-22T07:00:00Z"
    },
    @{
        title       = "M2 – Product Management"
        description = "Đăng sản phẩm (form + upload ảnh), quản lý danh sách (sửa/tạm ẩn/xoá), quản lý tồn kho (Inventory). Chỉ seller đã xác minh mới đăng được. Rate limit + reCaptcha."
        due_on      = "2027-01-05T07:00:00Z"
    },
    @{
        title       = "M3 – Order Management"
        description = "Xác nhận đơn hàng, in phiếu vận chuyển (giả lập), cập nhật trạng thái đơn hàng (giao hàng thành công/thất bại), quản lý khiếu nại."
        due_on      = "2027-01-19T07:00:00Z"
    },
    @{
        title       = "M4 – Marketing & Vouchers"
        description = "Tạo mã giảm giá và voucher theo sản phẩm cụ thể, quản lý chương trình khuyến mãi."
        due_on      = "2027-01-26T07:00:00Z"
    },
    @{
        title       = "M5 – Reviews & Feedback"
        description = "Xem đánh giá sản phẩm do người mua gửi, trả lời phản hồi, gửi phản hồi hệ thống (Feedback)."
        due_on      = "2027-02-02T07:00:00Z"
    },
    @{
        title       = "M6 – Analytics & Dashboard"
        description = "Báo cáo doanh số, số đơn hàng theo tuần/tháng. Dashboard tải nhanh kể cả khi có hàng trăm sản phẩm. Cache và tối ưu query."
        due_on      = "2027-02-09T07:00:00Z"
    },
    @{
        title       = "M7 – Security & Performance"
        description = "Seller đã xác minh mới được đăng. Rate limiting API. reCaptcha. Log chi tiết lỗi. Load balancing + Nginx. JMeter load test + security test."
        due_on      = "2027-02-16T07:00:00Z"
    },
    @{
        title       = "M8 – DevOps & Infrastructure"
        description = "CI/CD với Jenkins và GitHub Actions. Kubernetes (K8s) đảm bảo Zero Downtime khi deploy. Docker Compose cho môi trường dev. Jira team management."
        due_on      = "2027-02-28T07:00:00Z"
    }
)

Write-Host "Dang tao $($milestones.Count) milestones cho $OWNER/$REPO..." -ForegroundColor Cyan

foreach ($ms in $milestones) {
    $body = $ms | ConvertTo-Json
    try {
        $response = Invoke-RestMethod -Uri $BASE -Method POST -Headers $headers -Body $body -ContentType "application/json"
        Write-Host "  [OK] $($response.title) - #$($response.number)" -ForegroundColor Green
    }
    catch {
        $msg = $_.ErrorDetails.Message | ConvertFrom-Json -ErrorAction SilentlyContinue
        Write-Host "  [FAIL] $($ms.title): $($msg.message)" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "Xem milestones tai: https://github.com/$OWNER/$REPO/milestones" -ForegroundColor Cyan
