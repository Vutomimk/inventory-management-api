using InventoryManagement.Application.DTOs.Products;

namespace InventoryManagement.Application.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductResponseDto>> GetAllAsync(
        string? search,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStockOnly,
        int? categoryId,
        string sortBy,
        bool sortDescending,
        int page,
        int pageSize);

    Task<ProductResponseDto?> GetByIdAsync(int id);
    Task<ProductResponseDto> CreateAsync(CreateProductDto dto);
    Task<bool> UpdateAsync(int id, UpdateProductDto dto);
    Task<bool> DeleteAsync(int id);
    Task<IReadOnlyList<ProductResponseDto>> GetLowStockAsync();
    Task<IReadOnlyList<ProductResponseDto>> GetOutOfStockAsync();
}
