using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Services;

public class ProductService(
    IProductRepository repository,
    ICategoryRepository categoryRepository,
    ISupplierRepository supplierRepository) : IProductService
{
    public async Task<PagedResult<ProductResponseDto>> GetAllAsync(
        string? search,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStockOnly,
        int? categoryId,
        string sortBy,
        bool sortDescending,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await repository.GetPagedAsync(
            search, minPrice, maxPrice, inStockOnly,
            categoryId, sortBy, sortDescending, page, pageSize);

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

        var category = await GetActiveCategoryAsync(dto.CategoryId);
        var supplier = await GetActiveSupplierAsync(dto.SupplierId);

        var product = new Product
        {
            Name = dto.Name.Trim(),
            SKU = sku,
            Description = dto.Description?.Trim(),
            UnitPrice = dto.UnitPrice,
            MinimumStockLevel = dto.MinimumStockLevel,
            CategoryId = category?.Id,
            Category = category,
            SupplierId = supplier?.Id,
            Supplier = supplier,
            CreatedAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(product);
        return Map(product);
    }

    public async Task<bool> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await repository.GetByIdAsync(id);
        if (product is null) return false;

        var sku = dto.SKU.Trim();

        if (await repository.SkuExistsAsync(sku, id))
            throw new InvalidOperationException(
                "A product with this SKU already exists.");

        var category = await GetActiveCategoryAsync(dto.CategoryId);
        var supplier = await GetActiveSupplierAsync(dto.SupplierId);

        product.Name = dto.Name.Trim();
        product.SKU = sku;
        product.Description = dto.Description?.Trim();
        product.UnitPrice = dto.UnitPrice;
        product.MinimumStockLevel = dto.MinimumStockLevel;
        product.CategoryId = category?.Id;
        product.Category = category;
        product.SupplierId = supplier?.Id;
        product.Supplier = supplier;

        await repository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await repository.GetByIdAsync(id);
        if (product is null) return false;

        await repository.DeleteAsync(product);
        return true;
    }

    public async Task<IReadOnlyList<ProductResponseDto>> GetLowStockAsync() =>
        (await repository.GetLowStockAsync()).Select(Map).ToList();

    public async Task<IReadOnlyList<ProductResponseDto>> GetOutOfStockAsync() =>
        (await repository.GetOutOfStockAsync()).Select(Map).ToList();

    private async Task<Category?> GetActiveCategoryAsync(int? id)
    {
        if (!id.HasValue) return null;

        var category = await categoryRepository.GetByIdAsync(id.Value);

        if (category is null || !category.IsActive)
            throw new ArgumentException(
                "The selected category does not exist or is inactive.");

        return category;
    }

    private async Task<Supplier?> GetActiveSupplierAsync(int? id)
    {
        if (!id.HasValue) return null;

        var supplier = await supplierRepository.GetByIdAsync(id.Value);

        if (supplier is null || !supplier.IsActive)
            throw new ArgumentException(
                "The selected supplier does not exist or is inactive.");

        return supplier;
    }

    private static ProductResponseDto Map(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        SKU = product.SKU,
        Description = product.Description,
        UnitPrice = product.UnitPrice,
        QuantityInStock = product.QuantityInStock,
        MinimumStockLevel = product.MinimumStockLevel,
        CategoryId = product.CategoryId,
        CategoryName = product.Category?.Name,
        SupplierId = product.SupplierId,
        SupplierName = product.Supplier?.CompanyName,
        CreatedAtUtc = product.CreatedAtUtc
    };
}
