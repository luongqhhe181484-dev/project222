using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public interface IProductService
{
    Task<List<ProductListRow>> GetSellerProductsAsync(int sellerId, string? search, int page, int pageSize);
    Task<int> CountSellerProductsAsync(int sellerId, string? search);
    Task<ProductViewModel?> GetForEditAsync(int productId, int sellerId);
    Task<int> CreateAsync(ProductViewModel vm, int sellerId, string uploadRoot);
    Task<bool> UpdateAsync(ProductViewModel vm, int sellerId, string uploadRoot);
    Task<bool> ToggleHideAsync(int productId, int sellerId);
    Task<bool> DeleteAsync(int productId, int sellerId);
    Task<List<Category>> GetCategoriesAsync();
}
