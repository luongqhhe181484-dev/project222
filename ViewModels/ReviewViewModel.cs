using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.ViewModels;

public class ReviewListViewModel
{
    public List<ReviewItemViewModel> Reviews { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public int? RatingFilter { get; set; }
    public double AverageRating { get; set; }
    public int[] RatingCounts { get; set; } = new int[6];
    public double PositiveRate { get; set; }
}

public class ReviewItemViewModel
{
    public int Id { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string? SellerReply { get; set; }
    public bool HasReplied => !string.IsNullOrEmpty(SellerReply);
}

public class ReviewReplyViewModel
{
    public int ReviewId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nội dung phản hồi")]
    [StringLength(500, ErrorMessage = "Phản hồi không quá 500 ký tự")]
    [Display(Name = "Phản hồi")]
    public string Reply { get; set; } = string.Empty;
}
