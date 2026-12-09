using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public interface IReviewService
{
    Task<ReviewListVm> GetReviewsAsync(int sellerId, int? rating, string? status, string? search, int page = 1, int pageSize = 10);
    Task<(bool Success, string Message)> ReplyAsync(int reviewId, int sellerId, string replyContent);
    Task<List<SystemFeedbackItemVm>> GetSystemFeedbacksAsync(int sellerId);
    Task<(bool Success, string Message)> CreateSystemFeedbackAsync(int sellerId, string title, string category, string content);
}
