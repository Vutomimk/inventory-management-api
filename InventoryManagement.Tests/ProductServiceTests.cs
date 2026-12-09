using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Tests;

public class ProductServiceTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly FakeCategoryRepository _categories = new();
    private readonly FakeSupplierRepository _suppliers = new();

    private ProductService CreateService() =>
        new(_repository, _categories, _suppliers);

    [Fact]
    public async Task CreateAsync_ShouldCreateProductWithZeroStock()
    {
        var service = CreateService();

        var result = await service.CreateAsync(new CreateProductDto
        {
            Name = "  Dell Laptop  ",
            SKU = " DELL-001 ",
            Description = "Business laptop",
            UnitPrice = 14500
        });

        Assert.Equal(1, result.Id);
        Assert.Equal("Dell Laptop", result.Name);
        Assert.Equal("DELL-001", result.SKU);
        Assert.Equal(14500, result.UnitPrice);
        Assert.Equal(0, result.QuantityInStock);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectDuplicateSKU()
    {
        var service = CreateService();

        var dto = new CreateProductDto
        {
            Name = "Dell Laptop",
            SKU = "DELL-001",
            UnitPrice = 14500
        };

        await service.CreateAsync(dto);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldAssignCategoryAndSupplier()
    {
        _categories.Add(new Category
        {
            Id = 1,
            Name = "Laptops",
            IsActive = true
        });

        _suppliers.Add(new Supplier
        {
            Id = 1,
            CompanyName = "Dell South Africa",
            IsActive = true
        });

        var service = CreateService();

        var result = await service.CreateAsync(new CreateProductDto
        {
            Name = "Dell Latitude",
            SKU = "DELL-002",
            UnitPrice = 15000,
            CategoryId = 1,
            SupplierId = 1
        });

        Assert.Equal(1, result.CategoryId);
        Assert.Equal("Laptops", result.CategoryName);
        Assert.Equal(1, result.SupplierId);
        Assert.Equal("Dell South Africa", result.SupplierName);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectInactiveCategory()
    {
        _categories.Add(new Category
        {
            Id = 2,
            Name = "Inactive Category",
            IsActive = false
        });

        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync(new CreateProductDto
            {
                Name = "Test Product",
                SKU = "TEST-001",
                UnitPrice = 100,
                CategoryId = 2
            }));
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullForMissingProduct()
    {
        var service = CreateService();

        var result = await service.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateProductWithoutChangingStock()
    {
        var service = CreateService();

        var created = await service.CreateAsync(new CreateProductDto
        {
            Name = "Dell Laptop",
            SKU = "DELL-001",
            UnitPrice = 14500
        });

        // Simulate stock received through the Stock Movements feature.
        _repository.SetStock(created.Id, 25);

        var updated = await service.UpdateAsync(created.Id, new UpdateProductDto
        {
            Name = "Dell Latitude 5550",
            SKU = "DELL-001",
            UnitPrice = 13999.99m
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
            UnitPrice = 12000
        });

        var deleted = await service.DeleteAsync(created.Id);
        var result = await service.GetByIdAsync(created.Id);

        Assert.True(deleted);
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnCorrectPaginationMetadata()
    {
        var service = CreateService();

        for (var i = 1; i <= 3; i++)
        {
            await service.CreateAsync(new CreateProductDto
            {
                Name = $"Product {i}",
                SKU = $"PROD-{i:000}",
                UnitPrice = 100 * i
            });
        }

        var result = await service.GetAllAsync(
            null, null, null, null, null, "name", false, 2, 1);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(2, result.Page);
        Assert.Equal(1, result.PageSize);
        Assert.True(result.HasPreviousPage);
        Assert.True(result.HasNextPage);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task GetAllAsync_ShouldFilterByCategory()
    {
        _categories.Add(new Category
        {
            Id = 1,
            Name = "Laptops",
            IsActive = true
        });

        var service = CreateService();

        await service.CreateAsync(new CreateProductDto
        {
            Name = "Dell Laptop",
            SKU = "DELL-001",
            UnitPrice = 15000,
            CategoryId = 1
        });

        await service.CreateAsync(new CreateProductDto
        {
            Name = "Mouse",
            SKU = "MOUSE-001",
            UnitPrice = 250
        });

        var result = await service.GetAllAsync(
            null, null, null, null, 1, "name", false, 1, 10);

        Assert.Single(result.Items);
        Assert.Equal("Dell Laptop", result.Items[0].Name);
    }

    [Fact]
    public async Task GetAllAsync_ShouldSortProductsByPrice()
    {
        var service = CreateService();

        await service.CreateAsync(new CreateProductDto
        {
            Name = "Expensive Product",
            SKU = "EXP-001",
            UnitPrice = 900
        });

        await service.CreateAsync(new CreateProductDto
        {
            Name = "Cheap Product",
            SKU = "CHEAP-001",
            UnitPrice = 100
        });

        var ascending = await service.GetAllAsync(
            null, null, null, null, null, "price", false, 1, 10);

        var descending = await service.GetAllAsync(
            null, null, null, null, null, "price", true, 1, 10);

        Assert.Equal("Cheap Product", ascending.Items[0].Name);
        Assert.Equal("Expensive Product", descending.Items[0].Name);
    }
    private sealed class FakeProductRepository : IProductRepository
    {
        private readonly List<Product> _products = [];
        private int _nextId = 1;

        public void SetStock(int productId, int quantity)
        {
            var product = _products.First(p => p.Id == productId);
            product.QuantityInStock = quantity;
        }

        public Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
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

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            query = (sortBy.ToLowerInvariant(), sortDescending) switch
            {
                ("price", false) => query.OrderBy(p => p.UnitPrice),
                ("price", true) => query.OrderByDescending(p => p.UnitPrice),
                ("quantityinstock", false) => query.OrderBy(p => p.QuantityInStock),
                ("quantityinstock", true) => query.OrderByDescending(p => p.QuantityInStock),
                ("createdatutc", false) => query.OrderBy(p => p.CreatedAtUtc),
                ("createdatutc", true) => query.OrderByDescending(p => p.CreatedAtUtc),
                ("sku", false) => query.OrderBy(p => p.SKU),
                ("sku", true) => query.OrderByDescending(p => p.SKU),
                ("name", true) => query.OrderByDescending(p => p.Name),
                _ => query.OrderBy(p => p.Name)
            };

            var total = query.Count();

            var items = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Task.FromResult<(IReadOnlyList<Product>, int)>((items, total));
        }
        public Task<Product?> GetByIdAsync(int id) =>
            Task.FromResult(_products.FirstOrDefault(p => p.Id == id));

        public Task<bool> SkuExistsAsync(
            string sku,
            int? excludeProductId = null) =>
            Task.FromResult(_products.Any(p =>
                p.SKU == sku && p.Id != excludeProductId));

        public Task AddAsync(Product product)
        {
            product.Id = _nextId++;
            _products.Add(product);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync() => Task.CompletedTask;

        public Task DeleteAsync(Product product)
        {
            _products.Remove(product);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        private readonly List<Category> _items = [];

        public void Add(Category category) => _items.Add(category);

        public Task<IReadOnlyList<Category>> GetAllAsync() =>
            Task.FromResult<IReadOnlyList<Category>>(_items);

        public Task<Category?> GetByIdAsync(int id) =>
            Task.FromResult(_items.FirstOrDefault(c => c.Id == id));

        public Task<bool> NameExistsAsync(
            string name,
            int? excludeCategoryId = null) =>
            Task.FromResult(_items.Any(c =>
                string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase) &&
                (!excludeCategoryId.HasValue ||
                 c.Id != excludeCategoryId.Value)));

        public Task AddAsync(Category category)
        {
            _items.Add(category);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync() => Task.CompletedTask;
    }

    private sealed class FakeSupplierRepository : ISupplierRepository
    {
        private readonly List<Supplier> _items = [];

        public void Add(Supplier supplier) => _items.Add(supplier);

        public Task<IReadOnlyList<Supplier>> GetAllAsync() =>
            Task.FromResult<IReadOnlyList<Supplier>>(_items);

        public Task<Supplier?> GetByIdAsync(int id) =>
            Task.FromResult(_items.FirstOrDefault(s => s.Id == id));

        public Task AddAsync(Supplier supplier)
        {
            _items.Add(supplier);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync() => Task.CompletedTask;
    }
}




