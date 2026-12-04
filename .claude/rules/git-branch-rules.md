# Git Branch Rules – SellerHub

## Nhánh chính

| Branch | Mục đích | Ai được push |
|--------|----------|--------------|
| `main` | Production | Chỉ qua PR từ develop/hotfix |
| `develop` | Integration | Chỉ qua PR từ feature/fix |

## Quy trình tạo branch

```bash
# Luôn tạo từ develop
git checkout develop
git pull origin develop
git checkout -b feature/<tên-tính-năng>
```

## Naming convention
```
feature/product-upload        ✅
feature/order-status-update   ✅
fix/inventory-sync-bug        ✅
hotfix/login-crash            ✅
release/v1.0.0                ✅

Feature/ProductUpload         ❌  (không dùng CamelCase)
feature/dang-san-pham         ❌  (không dùng tiếng Việt)
fix-login                     ❌  (thiếu prefix)
```

## Merge strategy

```
feature/* → develop   (Squash merge + delete branch)
fix/*     → develop   (Squash merge + delete branch)
develop   → main      (Merge commit, tạo tag version)
hotfix/*  → main      (Merge commit) + → develop (cherry-pick)
```

## Commit convention

```
feat(product): thêm form đăng sản phẩm với upload ảnh
fix(order): sửa lỗi không cập nhật trạng thái đơn hàng
chore(deps): cập nhật package EF Core 9.0.1
docs(readme): cập nhật hướng dẫn chạy local
style(dashboard): căn chỉnh layout stats cards
refactor(service): tách ProductService thành interface
test(inventory): thêm unit test InventoryService
perf(dashboard): cache stats query 5 phút
ci(github): thêm workflow build và test
```

**KHÔNG** thêm `Co-Authored-By: Claude` vào commit message.

## Quy tắc bảo vệ branch

- Không `git push --force` lên `main` hoặc `develop`
- Không commit trực tiếp lên `main`
- Mọi merge vào `main` phải qua Pull Request
- PR phải có ít nhất 1 reviewer approve (nếu làm nhóm)

## Xóa branch sau merge

```bash
# Local
git branch -d feature/<tên>

# Remote (tự động nếu GitHub setting bật "Delete branch on merge")
git push origin --delete feature/<tên>
```

## Tag version khi release

```bash
git tag -a v1.0.0 -m "Release v1.0.0 - Seller core features"
git push origin v1.0.0
```

## Kiểm tra trước khi làm việc

```bash
git fetch origin
git log HEAD..origin/main --oneline   # có gì mới trên main không?
git log HEAD..origin/develop --oneline # có gì mới trên develop không?
git status                              # working tree sạch chưa?
```
