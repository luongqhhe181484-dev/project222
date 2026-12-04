using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập Email, Số điện thoại hoặc Tên đăng nhập.")]
    [Display(Name = "Tài khoản")]
    public string Identifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
