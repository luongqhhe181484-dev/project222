# Skill: pre-work-check

Trước khi bắt đầu bất kỳ task nào, chạy kiểm tra branch và trạng thái repo.

## Các bước

```bash
# 1. Fetch remote
git fetch origin

# 2. Kiểm tra main có commit mới không
git log HEAD..origin/main --oneline

# 3. Kiểm tra working tree
git status

# 4. Xem task log gần nhất
ls .claude/logs/tasks/ | sort -r | head -5
```

## Quyết định dựa trên kết quả

- Nếu `origin/main` có commit mới → thông báo cho user, hỏi có muốn merge không
- Nếu working tree có file chưa commit → nhắc commit hoặc stash trước
- Nếu đang trên `main` → tạo branch mới trước khi làm: `git checkout -b feature/<name>`
- Đọc task log liên quan (nếu có) để biết AI phiên trước đã làm gì
