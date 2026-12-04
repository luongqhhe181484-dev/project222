using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.Models;

public class RegisterSellerViewModel
{
    // Thông tin tài khoản ban đầu (chỉ hiển thị từ Server, không nhận ghi đè từ Client)
    public string? AccountUsername { get; set; }
    public string? AccountEmail { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên Gian hàng của bạn.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên Gian hàng cần từ 3 đến 100 ký tự.")]
    public string StoreName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên chủ Gian hàng.")]
    [StringLength(100, ErrorMessage = "Họ tên không vượt quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ lấy hàng.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ lấy hàng.")]
    [StringLength(100, ErrorMessage = "Địa chỉ không vượt quá 100 ký tự.")]
    public string Street { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Tỉnh / Thành phố.")]
    [StringLength(50, ErrorMessage = "Tỉnh / Thành phố không vượt quá 50 ký tự.")]
    public string City { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu tài khoản hiện tại để xác nhận bảo mật.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;
}
