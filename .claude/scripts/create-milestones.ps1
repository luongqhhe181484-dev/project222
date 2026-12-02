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
        title       = "M1 - Auth & Store Setup"
        description = "Dang nhap, chuyen doi sang che do ban hang, cap nhat ho so cua hang (ten, banner, mo ta), xac minh seller."
        due_on      = "2026-12-04T07:00:00Z"
    },
    @{
        title       = "M2 - Product Management"
        description = "Dang san pham (form + upload anh), quan ly danh sach (sua/tam an/xoa), quan ly ton kho (Inventory). Chi seller da xac minh moi dang duoc. Rate limit + reCaptcha."
        due_on      = "2026-12-06T07:00:00Z"
    },
    @{
        title       = "M3 - Order Management"
        description = "Xac nhan don hang, in phieu van chuyen (gia lap), cap nhat trang thai don hang (giao hang thanh cong/that bai), quan ly khieu nai."
        due_on      = "2026-12-08T07:00:00Z"
    },
    @{
        title       = "M4 - Marketing & Vouchers"
        description = "Tao ma giam gia va voucher theo san pham cu the, quan ly chuong trinh khuyen mai."
        due_on      = "2026-12-09T07:00:00Z"
    },
    @{
        title       = "M5 - Reviews & Feedback"
        description = "Xem danh gia san pham do nguoi mua gui, tra loi phan hoi, gui phan hoi he thong (Feedback)."
        due_on      = "2026-12-10T07:00:00Z"
    },
    @{
        title       = "M6 - Analytics & Dashboard"
        description = "Bao cao doanh so, so don hang theo tuan/thang. Dashboard tai nhanh ke ca khi co hang tram san pham. Cache va toi uu query."
        due_on      = "2026-12-11T07:00:00Z"
    },
    @{
        title       = "M7 - Security & Performance"
        description = "Seller da xac minh moi duoc dang. Rate limiting API. reCaptcha. Log chi tiet loi. Load balancing + Nginx. JMeter load test + security test."
        due_on      = "2026-12-12T07:00:00Z"
    },
    @{
        title       = "M8 - DevOps & Infrastructure"
        description = "CI/CD voi Jenkins va GitHub Actions. Kubernetes (K8s) dam bao Zero Downtime khi deploy. Docker Compose cho moi truong dev. Jira team management."
        due_on      = "2026-12-13T07:00:00Z"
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
