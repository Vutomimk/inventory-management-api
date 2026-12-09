
using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Tests;

public class ProductServiceTests
{
    private readonly FakeProductRepository _repository = new();
    private ProductService CreateService() => new(_repository);

    [Fact]
    public async Task CreateAsync_ShouldCreateProduct()
    {
        var service = CreateService();

        var result = await service.CreateAsync(new CreateProductDto
        {
            Name = "  Dell Laptop  ",
            SKU = " DELL-001 ",
            Description = "Business laptop",
            UnitPrice = 14500,
            QuantityInStock = 20
        });

        Assert.Equal(1, result.Id);
        Assert.Equal("Dell Laptop", result.Name);
        Assert.Equal("DELL-001", result.SKU);
        Assert.Equal(14500, result.UnitPrice);
        Assert.Equal(20, result.QuantityInStock);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectDuplicateSKU()
    {
        var service = CreateService();

        var dto = new CreateProductDto
        {
            Name = "Dell Laptop",
            SKU = "DELL-001",
            UnitPrice = 14500,
            QuantityInStock = 20
        };

        await service.CreateAsync(dto);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullForMissingProduct()
    {
        var service = CreateService();

        var result = await service.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateExistingProduct()
    {
        var service = CreateService();

        var created = await service.CreateAsync(new CreateProductDto
        {
            Name = "Dell Laptop",
            SKU = "DELL-001",
            UnitPrice = 14500,
            QuantityInStock = 20
        });

        var updated = await service.UpdateAsync(created.Id, new UpdateProductDto
        {
            Name = "Dell Latitude 5550",
            SKU = "DELL-001",
            UnitPrice = 13999.99m,
            QuantityInStock = 25
        });

        var result = await service.GetByIdAsync(created.Id);

        Assert.True(updated);
        Assert.Equal("Dell Latitude 5550", result!.Name);
        Assert.Equal(13999.99m, result.UnitPrice);
        Assert.Equal(25, result.QuantityInStock);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveExistingProduct()
    {
        var service = CreateService();

        var created = await service.CreateAsync(new CreateProductDto
        {
            Name = "HP Laptop",
            SKU = "HP-001",
            UnitPrice = 12000,
            QuantityInStock = 10
        });

        var deleted = await service.DeleteAsync(created.Id);
        var result = await service.GetByIdAsync(created.Id);

        Assert.True(deleted);
        Assert.Null(result);
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        private readonly List<Product> _products = [];
        private int _nextId = 1;

        public Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
            string? search,
            decimal? minPrice,
            decimal? maxPrice,
            bool? inStockOnly,
            int page,
            int pageSize)
        {
            var query = _products.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p =>
                    p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.SKU.Contains(search, StringComparison.OrdinalIgnoreCase));

            if (minPrice.HasValue)
                query = query.Where(p => p.UnitPrice >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => p.UnitPrice <= maxPrice.Value);

            if (inStockOnly == true)
                query = query.Where(p => p.QuantityInStock > 0);

            if (inStockOnly == false)
                query = query.Where(p => p.QuantityInStock == 0);

            var total = query.Count();

            var items = query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Task.FromResult<(IReadOnlyList<Product>, int)>((items, total));
        }

        public Task<Product?> GetByIdAsync(int id)
        {
            return Task.FromResult(
                _products.FirstOrDefault(p => p.Id == id));
        }

        public Task<bool> SkuExistsAsync(
            string sku,
            int? excludeProductId = null)
        {
            return Task.FromResult(_products.Any(p =>
                p.SKU == sku &&
                p.Id != excludeProductId));
        }

        public Task AddAsync(Product product)
        {
            product.Id = _nextId++;
            _products.Add(product);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync()
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Product product)
        {
            _products.Remove(product);
            return Task.CompletedTask;
        }
    }
}
