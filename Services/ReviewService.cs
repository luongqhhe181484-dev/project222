using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ReviewService
{
    private const int PageSize = 10;
    private readonly CloneEbayDbContext _db;

    public ReviewService(CloneEbayDbContext db) => _db = db;

    public async Task<ReviewListViewModel> GetListAsync(int sellerId, int page, int? ratingFilter)
    {
        var query = _db.Reviews
            .Include(r => r.Product)
            .Include(r => r.Reviewer)
            .Where(r => r.Product != null && r.Product.SellerId == sellerId);

        if (ratingFilter.HasValue)
            query = query.Where(r => r.Rating == ratingFilter);

        var allReviews = await _db.Reviews
            .Include(r => r.Product)
            .Where(r => r.Product != null && r.Product.SellerId == sellerId && r.Rating != null)
            .ToListAsync();

        var ratingCounts = new int[6];
        foreach (var r in allReviews)
            if (r.Rating >= 1 && r.Rating <= 5)
                ratingCounts[r.Rating.Value]++;

        double avg = allReviews.Count > 0 ? allReviews.Average(r => r.Rating ?? 0) : 0;
        double positiveRate = allReviews.Count > 0
            ? allReviews.Count(r => r.Rating >= 4) * 100.0 / allReviews.Count
            : 0;

        var total = await query.CountAsync();
        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new ReviewListViewModel
        {
            Reviews = reviews.Select(r => new ReviewItemViewModel
            {
                Id = r.Id,
                ProductTitle = r.Product?.Title ?? "",
                ProductImageUrl = GetFirstImage(r.Product?.Images),
                ReviewerName = r.Reviewer?.Username ?? "Khách",
                Rating = r.Rating ?? 0,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                SellerReply = r.SellerReply
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            RatingFilter = ratingFilter,
            AverageRating = Math.Round(avg, 1),
            RatingCounts = ratingCounts,
            PositiveRate = Math.Round(positiveRate, 1)
        };
    }

    public async Task<(bool success, string? error)> ReplyAsync(int sellerId, int reviewId, string reply)
    {
        var review = await _db.Reviews
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == reviewId && r.Product != null && r.Product.SellerId == sellerId);

        if (review == null) return (false, "Không tìm thấy đánh giá.");
        if (!string.IsNullOrEmpty(review.SellerReply)) return (false, "Bạn đã phản hồi đánh giá này rồi.");

        review.SellerReply = reply;
        await _db.SaveChangesAsync();
        return (true, null);
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
