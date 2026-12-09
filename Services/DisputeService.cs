using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class DisputeService
{
    private const int PageSize = 10;
    private readonly CloneEbayDbContext _db;

    public DisputeService(CloneEbayDbContext db) => _db = db;

    public async Task<DisputeListViewModel> GetListAsync(int sellerId, int page, string? statusFilter)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var sellerOrderIds = await _db.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .Select(oi => oi.OrderId ?? 0)
            .Distinct()
            .ToListAsync();

        var query = _db.Disputes
            .Include(d => d.RaisedByUser)
            .Where(d => d.OrderId != null && sellerOrderIds.Contains(d.OrderId.Value));

        if (!string.IsNullOrEmpty(statusFilter))
            query = query.Where(d => d.Status == statusFilter);

        var total = await query.CountAsync();
        var openCount = await _db.Disputes
            .CountAsync(d => d.OrderId != null && sellerOrderIds.Contains(d.OrderId.Value) && d.Status == "Open");

        var disputes = await query
            .OrderByDescending(d => d.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new DisputeListViewModel
        {
            Disputes = disputes.Select(d => new DisputeItemViewModel
            {
                Id = d.Id,
                OrderId = d.OrderId ?? 0,
                RaisedByName = d.RaisedByUser?.Username ?? "Khách",
                Description = d.Description ?? "",
                Status = d.Status ?? "Open",
                CreatedAt = d.CreatedAt
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            StatusFilter = statusFilter,
            OpenCount = openCount
        };
    }

    public async Task<DisputeDetailViewModel?> GetDetailAsync(int disputeId, int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var sellerOrderIds = await _db.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .Select(oi => oi.OrderId ?? 0)
            .Distinct()
            .ToListAsync();

        var dispute = await _db.Disputes
            .Include(d => d.RaisedByUser)
            .Include(d => d.Order)
            .FirstOrDefaultAsync(d => d.Id == disputeId
                && d.OrderId != null && sellerOrderIds.Contains(d.OrderId.Value));

        if (dispute == null) return null;

        return new DisputeDetailViewModel
        {
            Id = dispute.Id,
            OrderId = dispute.OrderId ?? 0,
            RaisedByName = dispute.RaisedByUser?.Username ?? "Khách",
            RaisedByEmail = dispute.RaisedByUser?.Email,
            Description = dispute.Description ?? "",
            Status = dispute.Status ?? "Open",
            CreatedAt = dispute.CreatedAt,
            SellerResponse = dispute.Resolution,
            OrderTotal = dispute.Order?.TotalPrice
        };
    }

    public async Task<(bool success, string? error)> RespondAsync(int disputeId, int sellerId, string response, string newStatus)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var sellerOrderIds = await _db.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .Select(oi => oi.OrderId ?? 0)
            .Distinct()
            .ToListAsync();

        var dispute = await _db.Disputes
            .FirstOrDefaultAsync(d => d.Id == disputeId
                && d.OrderId != null && sellerOrderIds.Contains(d.OrderId.Value));

        if (dispute == null) return (false, "Không tìm thấy khiếu nại.");

        if (dispute.Status is "Resolved" or "Rejected")
            return (false, "Khiếu nại đã kết thúc, không thể thay đổi.");
        if (newStatus is not ("InProgress" or "Resolved" or "Rejected"))
            return (false, "Trạng thái khiếu nại không hợp lệ.");
        response = response?.Trim() ?? "";
        if (response.Length == 0 || response.Length > 1000)
            return (false, "Phản hồi phải có từ 1 đến 1000 ký tự.");

        dispute.Resolution = response;
        dispute.Status = newStatus;
        await _db.SaveChangesAsync();
        return (true, null);
    }
}
