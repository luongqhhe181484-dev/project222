using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace SellerPlatform.Models;

public class RegisterSellerViewModel : IValidatableObject
{
    private static readonly Regex UnaccentedUpperNameRegex = new(@"^[A-Z]+(\s+[A-Z]+)+$", RegexOptions.Compiled);
    private static readonly Regex CccdRegex = new(@"^\d{12}$", RegexOptions.Compiled);
    private static readonly Regex BankAccountRegex = new(@"^\d{6,20}$", RegexOptions.Compiled);
    private static readonly Regex SwiftRegex = new(@"^[A-Z]{6}[A-Z0-9]{2}([A-Z0-9]{3})?$", RegexOptions.Compiled);
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private const long MaxKycImageBytes = 5 * 1024 * 1024; // 5 MB

    // Thông tin tài khoản ban đầu (chỉ hiển thị từ Server, không nhận ghi đè từ Client)
    public string? AccountUsername { get; set; }
    public string? AccountEmail { get; set; }

    // 1. Thông tin Gian hàng & Địa chỉ lấy hàng
    [Required(ErrorMessage = "Vui lòng nhập tên Gian hàng của bạn.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên Gian hàng cần từ 3 đến 100 ký tự.")]
    public string StoreName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ lấy hàng.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ thường trú / nơi lấy hàng.")]
    [StringLength(100, ErrorMessage = "Địa chỉ không vượt quá 100 ký tự.")]
    public string Street { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Tỉnh / Thành phố.")]
    [StringLength(50, ErrorMessage = "Tỉnh / Thành phố không vượt quá 50 ký tự.")]
    public string City { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    // 2. Thông tin Định danh CCCD (eKYC chuẩn eBay)
    [Required(ErrorMessage = "Vui lòng nhập Họ và tên trên CCCD (viết hoa không dấu, VD: NGUYEN VAN A).")]
    [StringLength(100, ErrorMessage = "Họ tên không vượt quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số CCCD gắn chip (12 chữ số).")]
    public string NationalIdNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ngày tháng năm sinh trên CCCD.")]
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày hết hạn (Có giá trị đến) trên CCCD.")]
    [DataType(DataType.Date)]
    public DateTime? IdExpiryDate { get; set; }

    [Required(ErrorMessage = "Vui lòng tải lên ảnh CCCD mặt trước.")]
    public IFormFile? IdFrontImage { get; set; }

    [Required(ErrorMessage = "Vui lòng tải lên ảnh CCCD mặt sau.")]
    public IFormFile? IdBackImage { get; set; }

    // 3. Thông tin Liên kết Tài khoản Ngân hàng (Payouts)
    [Required(ErrorMessage = "Vui lòng nhập Tên chủ tài khoản ngân hàng.")]
    [StringLength(100, ErrorMessage = "Tên chủ tài khoản không vượt quá 100 ký tự.")]
    public string BankAccountHolderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Số tài khoản ngân hàng.")]
    public string BankAccountNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn hoặc nhập Mã SWIFT/BIC ngân hàng.")]
    public string BankSwiftCode { get; set; } = string.Empty;

    // 4. Xác nhận mật khẩu & Mã OTP giả lập
    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu tài khoản hiện tại để xác nhận bảo mật.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mã OTP 6 chữ số (bấm Gửi mã OTP để nhận mã giả lập).")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã OTP phải gồm đúng 6 chữ số.")]
    public string OtpCode { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var normalizedFullName = NormalizeSpaces(FullName);
        if (!string.IsNullOrEmpty(normalizedFullName) && !UnaccentedUpperNameRegex.IsMatch(normalizedFullName))
        {
            yield return new ValidationResult(
                "Họ tên trên CCCD phải viết IN HOA KHÔNG DẤU và gồm ít nhất 2 từ (ví dụ: NGUYEN VAN A).",
                new[] { nameof(FullName) });
        }

        var cccd = NationalIdNumber?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(cccd) && !CccdRegex.IsMatch(cccd))
        {
            yield return new ValidationResult(
                "Số CCCD bắt buộc gồm đúng 12 chữ số.",
                new[] { nameof(NationalIdNumber) });
        }

        if (DateOfBirth.HasValue)
        {
            var today = DateTime.Today;
            if (DateOfBirth.Value.Date > today)
            {
                yield return new ValidationResult(
                    "Ngày sinh không hợp lệ.",
                    new[] { nameof(DateOfBirth) });
            }
            else if (DateOfBirth.Value.Date.AddYears(18) > today)
            {
                yield return new ValidationResult(
                    "Chủ tài khoản phải từ đủ 18 tuổi trở lên mới được mở gian hàng.",
                    new[] { nameof(DateOfBirth) });
            }
        }

        if (IdExpiryDate.HasValue && IdExpiryDate.Value.Date <= DateTime.Today)
        {
            yield return new ValidationResult(
                "CCCD đã hết hạn sử dụng. Vui lòng dùng giấy tờ còn hiệu lực.",
                new[] { nameof(IdExpiryDate) });
        }

        foreach (var err in ValidateImageFile(IdFrontImage, nameof(IdFrontImage), "mặt trước"))
            yield return err;

        foreach (var err in ValidateImageFile(IdBackImage, nameof(IdBackImage), "mặt sau"))
            yield return err;

        var normalizedHolder = NormalizeSpaces(BankAccountHolderName);
        if (!string.IsNullOrEmpty(normalizedHolder))
        {
            if (!UnaccentedUpperNameRegex.IsMatch(normalizedHolder))
            {
                yield return new ValidationResult(
                    "Tên chủ tài khoản ngân hàng phải viết IN HOA KHÔNG DẤU (ví dụ: NGUYEN VAN A).",
                    new[] { nameof(BankAccountHolderName) });
            }
            else if (!string.IsNullOrEmpty(normalizedFullName) &&
                     !string.Equals(normalizedHolder, normalizedFullName, StringComparison.Ordinal))
            {
                yield return new ValidationResult(
                    "Tên chủ tài khoản ngân hàng phải trùng khớp 100% với Họ và tên trên CCCD.",
                    new[] { nameof(BankAccountHolderName) });
            }
        }

        var bankAcc = BankAccountNumber?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(bankAcc) && !BankAccountRegex.IsMatch(bankAcc))
        {
            yield return new ValidationResult(
                "Số tài khoản ngân hàng phải gồm 6 đến 20 chữ số (không nhập khoảng trắng hoặc ký tự đặc biệt).",
                new[] { nameof(BankAccountNumber) });
        }

        var swift = BankSwiftCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!string.IsNullOrEmpty(swift) && !SwiftRegex.IsMatch(swift))
        {
            yield return new ValidationResult(
                "Mã SWIFT/BIC phải gồm 8 hoặc 11 ký tự viết hoa hợp lệ (VD: BFTVVNVX, VTCBVNVX, ASCBVNVX).",
                new[] { nameof(BankSwiftCode) });
        }
    }

    public static string NormalizeSpaces(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        return Regex.Replace(input.Trim(), @"\s+", " ");
    }

    private static IEnumerable<ValidationResult> ValidateImageFile(IFormFile? file, string memberName, string sideLabel)
    {
        if (file == null) yield break;

        if (file.Length == 0)
        {
            yield return new ValidationResult($"File ảnh CCCD {sideLabel} không hợp lệ (0 byte).", new[] { memberName });
            yield break;
        }

        if (file.Length > MaxKycImageBytes)
        {
            yield return new ValidationResult($"Ảnh CCCD {sideLabel} không được vượt quá 5MB.", new[] { memberName });
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedImageExtensions.Contains(ext))
        {
            yield return new ValidationResult($"Ảnh CCCD {sideLabel} chỉ hỗ trợ .jpg, .jpeg, .png hoặc .webp.", new[] { memberName });
        }
    }
}
