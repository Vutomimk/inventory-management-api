
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Interfaces;

public interface IProductRepository
{
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string? search,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStockOnly,
        int page,
        int pageSize);

    Task<Product?> GetByIdAsync(int id);

    Task<bool> SkuExistsAsync(string sku, int? excludeProductId = null);

    Task AddAsync(Product product);

    Task SaveChangesAsync();

    Task DeleteAsync(Product product);
}
