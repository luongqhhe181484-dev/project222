# Task: Thiết lập cấu trúc Claude Code cho dự án

**Ngày:** 2026-12-02  
**Branch:** main  
**Trạng thái:** completed  

## Đã làm
- Tạo `CLAUDE.md` – file chỉ dẫn chính, đọc mỗi phiên làm việc
- Tạo `.claude/skills/pre-work-check.md` – skill kiểm tra main trước khi làm
- Tạo `.claude/skills/post-task.md` – skill nhắc commit và ghi log sau task
- Tạo `.claude/rules/ui-rules.md` – quy tắc giao diện Bootstrap 5, màu sắc, layout
- Tạo `.claude/rules/git-branch-rules.md` – quy tắc branch, commit convention
- Tạo `.claude/logs/sessions/` – thư mục log theo phiên
- Tạo `.claude/logs/tasks/` – thư mục log theo task

## Files thay đổi
- `CLAUDE.md` (tạo mới)
- `.claude/skills/pre-work-check.md` (tạo mới)
- `.claude/skills/post-task.md` (tạo mới)
- `.claude/rules/ui-rules.md` (tạo mới)
- `.claude/rules/git-branch-rules.md` (tạo mới)

## Commit
- `58baa52` – chore: them CLAUDE.md, cau truc .claude voi logs/skills/rules

## Chú ý cho AI phiên sau
- CLAUDE.md là file bắt buộc đọc đầu mỗi phiên
- Luôn tạo log session mới tại `.claude/logs/sessions/YYYY-MM-DD_<topic>.md`
- Luôn tạo log task tại `.claude/logs/tasks/<task-name>.md` khi hoàn thành
- Không commit `Co-Authored-By: Claude` vào git message
