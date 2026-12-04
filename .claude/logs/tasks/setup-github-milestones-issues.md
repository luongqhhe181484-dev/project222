# Task: Thiết lập GitHub Milestones & Issues

**Ngày:** 2026-12-02  
**Branch:** main  
**Trạng thái:** completed  

## Đã làm
- Tạo 8 milestones trên GitHub với deadline từ 04/12 → 13/12/2026
- Tạo 14 labels phân loại issues
- Tạo 25 issues từ toàn bộ yêu cầu nhóm 2 (Seller)
- Assign 20 issues cho 4 thành viên có GitHub account
- Issues #14 #15 #16 #17 #18 chờ assign cho TV5 (duc anh)

## Files thay đổi
- `.claude/scripts/create-milestones.ps1` (tạo mới, chỉnh deadline)

## Commits
- `58baa52` – chore: them CLAUDE.md, cau truc .claude voi logs/skills/rules
- `1945f54` – chore: cap nhat deadline milestones ve 13/12/2026

## Chú ý cho AI phiên sau
- Cần GitHub username của duc anh để assign issues #14–#18
- Khi biết username, dùng lệnh sau để assign:
  ```powershell
  $url = "https://api.github.com/repos/luongqhhe181484-dev/project222/issues/<number>"
  Invoke-RestMethod -Uri $url -Method PATCH -Headers $headers -Body '{"assignees":["<username>"]}' -ContentType "application/json"
  ```
