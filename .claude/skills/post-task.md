# Skill: post-task

Sau khi hoàn thành 1 task, thực hiện checklist này.

## Checklist

1. **Test tính năng vừa làm** – chạy app và kiểm tra thủ công
2. **Kiểm tra file thay đổi** – `git diff --stat`
3. **Stage file cụ thể** – `git add <file1> <file2>` (không dùng `git add -A`)
4. **Commit** – `git commit -m "<type>: mô tả"`
5. **Push** – `git push origin <branch>`
6. **Ghi task log** vào `.claude/logs/tasks/<task-name>.md`
7. **Nhắc tạo PR** nếu task đã xong và cần merge vào develop

## Nhắc nhở commit

> Bạn vừa hoàn thành task. Hãy commit code lên git trước khi kết thúc phiên!
> `git add <files> && git commit -m "feat: ..." && git push`

## Format task log

```markdown
# Task: <tên>
Date: <YYYY-MM-DD>
Branch: <branch-name>
Status: completed

## Đã làm
- <mô tả việc đã làm>

## Files thay đổi
- <danh sách file>

## Commit
<hash hoặc message>

## Chú ý cho AI phiên sau
- <ghi chú quan trọng nếu có>
```
