# Session Log – 2026-12-02 (Project Setup)

**Ngày:** 2026-12-02  
**Chủ đề:** Khởi tạo cấu trúc dự án, GitHub Milestones, Issues, phân công thành viên  
**Branch:** main  
**Trạng thái:** Hoàn thành  

---

## Những gì đã làm trong phiên này

### 1. Cấu hình Git
- Lưu rule: KHÔNG thêm `Co-Authored-By: Claude` vào commit message
- Chỉ hiện tài khoản user trên git history

### 2. Tạo CLAUDE.md
- File chỉ dẫn chính cho Claude Code, đọc mỗi phiên
- Bao gồm: workflow làm việc, quy tắc branch, UI rules, code rules, hướng dẫn logging

### 3. Tạo cấu trúc `.claude/`
```
.claude/
  logs/sessions/   ← log theo phiên (file này)
  logs/tasks/      ← log theo task
  skills/pre-work-check.md   ← kiểm tra main trước khi làm
  skills/post-task.md        ← nhắc commit + ghi log sau task
  rules/ui-rules.md          ← quy tắc giao diện chi tiết
  rules/git-branch-rules.md  ← quy tắc quản lý branch
  scripts/create-milestones.ps1 ← script tạo milestones GitHub
```

### 4. Tạo 8 GitHub Milestones (deadline 13/12/2026)
| # | Milestone | Deadline |
|---|-----------|----------|
| 1 | M1 – Auth & Store Setup | 04/12 |
| 2 | M2 – Product Management | 06/12 |
| 3 | M3 – Order Management | 08/12 |
| 4 | M4 – Marketing & Vouchers | 09/12 |
| 5 | M5 – Reviews & Feedback | 10/12 |
| 6 | M6 – Analytics & Dashboard | 11/12 |
| 7 | M7 – Security & Performance | 12/12 |
| 8 | M8 – DevOps & Infrastructure | 13/12 |

### 5. Tạo 14 Labels trên GitHub
`auth`, `store`, `product`, `inventory`, `order`, `voucher`, `review`, `feedback`, `dispute`, `dashboard`, `report`, `security`, `performance`, `devops`

### 6. Tạo 25 GitHub Issues (gán vào milestones)
- #2–#4   → M1 (Auth & Store)
- #5–#8   → M2 (Product)
- #9–#11  → M3 (Order)
- #12–#13 → M4 (Voucher)
- #14–#15 → M5 (Reviews)
- #16–#18 → M6 (Dashboard)
- #19–#21 → M7 (Security)
- #22–#26 → M8 (DevOps)

### 7. Đọc file phân công thành viên
File: `taido/Trang tính1.html`

| TV | Tên | GitHub | Phụ trách |
|----|-----|--------|-----------|
| TV1 | luong | `luongqhhe181484-dev` | Auth, Store, CI/CD, Jira |
| TV2 | tai | `taido12358` | Product, Rate limit, Log |
| TV3 | NhatMinh | `minhchn103` | Inventory, Voucher, JMeter |
| TV4 | quang trung | `Trungkomono` | Order, Dispute, K8s |
| TV5 | duc anh | ❓ chưa có | Review, Feedback, Report, Dashboard |

### 8. Assign 20 Issues cho 4 thành viên
- `luongqhhe181484-dev`: #2 #3 #4 #21 #22 #23 #26
- `taido12358`: #5 #6 #8 #19 #20
- `minhchn103`: #7 #12 #13 #25
- `Trungkomono`: #9 #10 #11 #24

**Còn tồn:** Issues #14 #15 #16 #17 #18 chưa assign (chờ GitHub username của duc anh – TV5)

---

## Commits trong phiên
- `58baa52` – chore: them CLAUDE.md, cau truc .claude voi logs/skills/rules va script tao milestones
- `1945f54` – chore: cap nhat deadline milestones ve 13/12/2026

## Links
- Repo: https://github.com/luongqhhe181484-dev/project222
- Issues: https://github.com/luongqhhe181484-dev/project222/issues
- Milestones: https://github.com/luongqhhe181484-dev/project222/milestones

## Chú ý cho AI phiên sau
- TV5 (duc anh) chưa có GitHub username → khi biết, assign issues #14 #15 #16 #17 #18
- Token GitHub đã dùng trong phiên này đã lộ → cần regenerate
- Dự án dùng ASP.NET Core 9 MVC, chưa có Controllers hay Services nào được viết
- Bước tiếp theo: bắt đầu code M1 (Auth & Store Setup) trên branch `feature/auth-store-setup`
