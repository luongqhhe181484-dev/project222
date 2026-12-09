using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ReviewService : IReviewService
{
    private readonly CloneEbayDbContext _db;

    public ReviewService(CloneEbayDbContext db)
    {
        _db = db;
    }

    public async Task<ReviewListVm> GetReviewsAsync(int sellerId, int? rating, string? status, string? search, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var baseQuery = _db.Reviews
            .AsNoTracking()
            .Where(r => r.Product != null && r.Product.SellerId == sellerId);

        var allStats = await baseQuery
            .Select(r => new { r.Rating, r.SellerReply })
            .ToListAsync();

        var totalReviews = allStats.Count;
        var avgRating = totalReviews > 0
            ? Math.Round((decimal)allStats.Average(x => x.Rating ?? 0), 2)
            : 0m;
        var positiveCount = allStats.Count(x => (x.Rating ?? 0) >= 4);
        var positiveRate = totalReviews > 0
            ? Math.Round((decimal)positiveCount * 100m / totalReviews, 2)
            : 0m;
        var unrepliedCount = allStats.Count(x => string.IsNullOrWhiteSpace(x.SellerReply));

        await SyncSellerFeedbackSummaryAsync(sellerId, avgRating, totalReviews, positiveRate);

        var filteredQuery = baseQuery;

        if (rating is >= 1 and <= 5)
        {
            filteredQuery = filteredQuery.Where(r => r.Rating == rating.Value);
        }

        if (string.Equals(status, "replied", StringComparison.OrdinalIgnoreCase))
        {
            filteredQuery = filteredQuery.Where(r => r.SellerReply != null && r.SellerReply != "");
        }
        else if (string.Equals(status, "unreplied", StringComparison.OrdinalIgnoreCase))
        {
            filteredQuery = filteredQuery.Where(r => r.SellerReply == null || r.SellerReply == "");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filteredQuery = filteredQuery.Where(r =>
                (r.Comment != null && r.Comment.Contains(term)) ||
                (r.Product != null && r.Product.Title != null && r.Product.Title.Contains(term)) ||
                (r.Reviewer != null && r.Reviewer.Username != null && r.Reviewer.Username.Contains(term)));
        }

        var totalFiltered = await filteredQuery.CountAsync();

        var items = await filteredQuery
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReviewItemVm
            {
                Id = r.Id,
                ProductId = r.ProductId ?? 0,
                ProductTitle = r.Product != null && r.Product.Title != null ? r.Product.Title : "Sản phẩm",
                ReviewerName = r.Reviewer != null && r.Reviewer.Username != null ? r.Reviewer.Username : "Khách hàng",
                Rating = r.Rating ?? 5,
                Comment = r.Comment ?? string.Empty,
                CreatedAt = r.CreatedAt,
                SellerReply = r.SellerReply,
                RepliedAt = r.RepliedAt
            })
            .ToListAsync();

        return new ReviewListVm
        {
            Items = items,
            AverageRating = avgRating,
            TotalReviews = totalReviews,
            PositiveRate = positiveRate,
            UnrepliedCount = unrepliedCount,
            FilterRating = rating,
            FilterStatus = status,
            Search = search,
            Page = page,
            PageSize = pageSize,
            TotalFiltered = totalFiltered
        };
    }

    public async Task<(bool Success, string Message)> ReplyAsync(int reviewId, int sellerId, string replyContent)
    {
        if (string.IsNullOrWhiteSpace(replyContent))
        {
            return (false, "Nội dung phản hồi không được để trống.");
        }

        var review = await _db.Reviews
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == reviewId && r.Product != null && r.Product.SellerId == sellerId);

        if (review == null)
        {
            return (false, "Không tìm thấy đánh giá thuộc cửa hàng của bạn.");
        }

        review.SellerReply = replyContent.Trim();
        review.RepliedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return (true, "Đã lưu câu trả lời đánh giá.");
    }

    public async Task<List<SystemFeedbackItemVm>> GetSystemFeedbacksAsync(int sellerId)
    {
        return await _db.SystemFeedbacks
            .AsNoTracking()
            .Where(f => f.SellerId == sellerId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new SystemFeedbackItemVm
            {
                Id = f.Id,
                Title = f.Title,
                Category = f.Category,
                Content = f.Content,
                Status = f.Status,
                CreatedAt = f.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<(bool Success, string Message)> CreateSystemFeedbackAsync(int sellerId, string title, string category, string content)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            return (false, "Vui lòng nhập đầy đủ tiêu đề và nội dung phản hồi.");
        }

        var entity = new SystemFeedback
        {
            SellerId = sellerId,
            Title = title.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "Góp ý chung" : category.Trim(),
            Content = content.Trim(),
            Status = "Submitted",
            CreatedAt = DateTime.UtcNow
        };

        _db.SystemFeedbacks.Add(entity);
        await _db.SaveChangesAsync();

        return (true, "Đã gửi phản hồi hệ thống thành công.");
    }

    private async Task SyncSellerFeedbackSummaryAsync(int sellerId, decimal avgRating, int totalReviews, decimal positiveRate)
    {
        var feedback = await _db.Feedbacks.FirstOrDefaultAsync(f => f.SellerId == sellerId);
        if (feedback == null)
        {
            _db.Feedbacks.Add(new Feedback
            {
                SellerId = sellerId,
                AverageRating = avgRating,
                TotalReviews = totalReviews,
                PositiveRate = positiveRate
            });
            await _db.SaveChangesAsync();
            return;
        }

        if (feedback.AverageRating != avgRating || feedback.TotalReviews != totalReviews || feedback.PositiveRate != positiveRate)
        {
            feedback.AverageRating = avgRating;
            feedback.TotalReviews = totalReviews;
            feedback.PositiveRate = positiveRate;
            await _db.SaveChangesAsync();
        }
    }
}
