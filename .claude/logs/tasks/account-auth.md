# Task: Account Authentication (Login / Register / Logout)
Date: 2026-12-03
Branch: feature/account-auth
Status: completed

## Đã làm
- AccountController: GET/POST Login, Register, Logout POST, AccessDenied
- IAccountService + AccountService: PBKDF2 password hash/verify (hỗ trợ plain-text fallback cho seed data)
- LoginViewModel, RegisterViewModel với DataAnnotations validation
- _LayoutAuth.cshtml: layout riêng cho trang auth (không có header/nav)
- Views/Account/Login.cshtml, Register.cshtml, AccessDenied.cshtml
- Đăng ký IAccountService vào DI container trong Program.cs
- Cookie auth claims: Id, Name, Email, Role, AvatarUrl

## Files thay đổi
- Controllers/AccountController.cs (mới)
- Services/IAccountService.cs (mới)
- Services/AccountService.cs (mới)
- ViewModels/LoginViewModel.cs (mới)
- ViewModels/RegisterViewModel.cs (mới)
- Views/Account/Login.cshtml (mới)
- Views/Account/Register.cshtml (mới)
- Views/Account/AccessDenied.cshtml (mới)
- Views/Shared/_LayoutAuth.cshtml (mới)
- Program.cs (cập nhật: đăng ký service)

## Chú ý cho AI phiên sau
- Password hash: PBKDF2 SHA256, format "salt.hash" (Base64). Cũng verify plain-text cho seed data.
- Role mặc định khi Register: "Seller"
- Routing: Account/Login là trang đầu tiên (cấu hình trong Program.cs)
- _LayoutAuth.cshtml dùng cho tất cả trang không cần nav header
