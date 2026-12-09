using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Interfaces;

public interface IProductRepository
{
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string? search,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStockOnly,
        int? categoryId,
        string sortBy,
        bool sortDescending,
        int page,
        int pageSize);

    Task<Product?> GetByIdAsync(int id);
    Task<bool> SkuExistsAsync(string sku, int? excludeProductId = null);
    Task AddAsync(Product product);
    Task SaveChangesAsync();
    Task DeleteAsync(Product product);

    async Task<IReadOnlyList<Product>> GetLowStockAsync()
    {
        var result = await GetPagedAsync(
            null, null, null, null, null, "name", false, 1, int.MaxValue);

        return result.Items
            .Where(p => p.QuantityInStock > 0 &&
                        p.QuantityInStock <= p.MinimumStockLevel)
            .ToList();
    }

    async Task<IReadOnlyList<Product>> GetOutOfStockAsync()
    {
        var result = await GetPagedAsync(
            null, null, null, false, null, "name", false, 1, int.MaxValue);

        return result.Items
            .Where(p => p.QuantityInStock == 0)
            .ToList();
    }
}
