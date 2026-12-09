using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.ViewModels;

public class DisputeListViewModel
{
    public List<DisputeItemViewModel> Disputes { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? StatusFilter { get; set; }
    public int OpenCount { get; set; }
}

public class DisputeItemViewModel
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string RaisedByName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public string StatusBadge => Status switch
    {
        "Open" => "danger",
        "InProgress" => "warning",
        "Resolved" => "success",
        _ => "secondary"
    };
}

public class DisputeDetailViewModel
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string RaisedByName { get; set; } = string.Empty;
    public string? RaisedByEmail { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public string? SellerResponse { get; set; }
    public string? AdminResult { get; set; }
    public bool ResolvedByAdmin { get; set; }
    public decimal? OrderTotal { get; set; }

    [StringLength(1000, ErrorMessage = "Phản hồi không quá 1000 ký tự")]
    [Display(Name = "Phản hồi của bạn")]
    public string? NewResponse { get; set; }
}
