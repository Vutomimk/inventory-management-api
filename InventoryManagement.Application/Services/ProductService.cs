
using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Services;

public class ProductService(IProductRepository repository) : IProductService
{
    public async Task<PagedResult<ProductResponseDto>> GetAllAsync(
        string? search,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStockOnly,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await repository.GetPagedAsync(
            search, minPrice, maxPrice, inStockOnly, page, pageSize);

        return new PagedResult<ProductResponseDto>
        {
            Items = result.Items.Select(Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = result.TotalCount
        };
    }

    public async Task<ProductResponseDto?> GetByIdAsync(int id)
    {
        var product = await repository.GetByIdAsync(id);
        return product is null ? null : Map(product);
    }

    public async Task<ProductResponseDto> CreateAsync(CreateProductDto dto)
    {
        var sku = dto.SKU.Trim();

        if (await repository.SkuExistsAsync(sku))
            throw new InvalidOperationException(
                "A product with this SKU already exists.");

        var product = new Product
        {
            Name = dto.Name.Trim(),
            SKU = sku,
            Description = dto.Description?.Trim(),
            UnitPrice = dto.UnitPrice,
            QuantityInStock = dto.QuantityInStock,
            CreatedAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(product);

        return Map(product);
    }

    public async Task<bool> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await repository.GetByIdAsync(id);

        if (product is null)
            return false;

        var sku = dto.SKU.Trim();

        if (await repository.SkuExistsAsync(sku, id))
            throw new InvalidOperationException(
                "A product with this SKU already exists.");

        product.Name = dto.Name.Trim();
        product.SKU = sku;
        product.Description = dto.Description?.Trim();
        product.UnitPrice = dto.UnitPrice;
        product.QuantityInStock = dto.QuantityInStock;

        await repository.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await repository.GetByIdAsync(id);

        if (product is null)
            return false;

        await repository.DeleteAsync(product);

        return true;
    }

    private static ProductResponseDto Map(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        SKU = product.SKU,
        Description = product.Description,
        UnitPrice = product.UnitPrice,
        QuantityInStock = product.QuantityInStock,
        CreatedAtUtc = product.CreatedAtUtc
    };
}
