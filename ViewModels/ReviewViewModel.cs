using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.ViewModels;

public class ReviewItemVm
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string ReviewerName { get; set; } = "Khách hàng";
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public string? SellerReply { get; set; }
    public DateTime? RepliedAt { get; set; }
    public bool IsReplied => !string.IsNullOrWhiteSpace(SellerReply);
}

public class ReviewListVm
{
    public List<ReviewItemVm> Items { get; set; } = new();
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public decimal PositiveRate { get; set; }
    public int UnrepliedCount { get; set; }

    public int? FilterRating { get; set; }
    public string? FilterStatus { get; set; }
    public string? Search { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalFiltered { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalFiltered / PageSize);
}

public class SystemFeedbackItemVm
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "Submitted";
    public DateTime CreatedAt { get; set; }
}

public class SystemFeedbackPageVm
{
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề phản hồi.")]
    [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    public string Category { get; set; } = "Góp ý chung";

    [Required(ErrorMessage = "Vui lòng nhập nội dung phản hồi.")]
    [MinLength(10, ErrorMessage = "Nội dung tối thiểu 10 ký tự.")]
    public string Content { get; set; } = string.Empty;

    public List<SystemFeedbackItemVm> History { get; set; } = new();
}
