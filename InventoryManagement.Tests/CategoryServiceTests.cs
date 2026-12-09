using InventoryManagement.Application.DTOs.Categories;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Tests;

public class CategoryServiceTests
{
    private readonly FakeCategoryRepository _repository = new();

    private CategoryService CreateService()
    {
        return new CategoryService(_repository);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateCategory()
    {
        var service = CreateService();

        var result = await service.CreateAsync(new CreateCategoryDto
        {
            Name = "  Electronics  ",
            Description = "  Electronic products  "
        });

        Assert.Equal(1, result.Id);
        Assert.Equal("Electronics", result.Name);
        Assert.Equal("Electronic products", result.Description);
        Assert.True(result.IsActive);
        Assert.Equal(0, result.ProductCount);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectDuplicateName()
    {
        var service = CreateService();

        var dto = new CreateCategoryDto
        {
            Name = "Electronics"
        };

        await service.CreateAsync(dto);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnCategoriesWithProductCounts()
    {
        _repository.Add(new Category
        {
            Id = 1,
            Name = "Electronics",
            Products = [new Product(), new Product()]
        });

        _repository.Add(new Category
        {
            Id = 2,
            Name = "Furniture",
            Products = [new Product()]
        });

        var result = await CreateService().GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(2, result[0].ProductCount);
        Assert.Equal(1, result[1].ProductCount);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnCategory()
    {
        _repository.Add(new Category
        {
            Id = 1,
            Name = "Electronics"
        });

        var result = await CreateService().GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal("Electronics", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullWhenNotFound()
    {
        var result = await CreateService().GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateCategory()
    {
        _repository.Add(new Category
        {
            Id = 1,
            Name = "Electronics",
            Description = "Old description"
        });

        var result = await CreateService().UpdateAsync(
            1,
            new UpdateCategoryDto
            {
                Name = "  Technology  ",
                Description = "  New description  "
            });

        Assert.NotNull(result);
        Assert.Equal("Technology", result.Name);
        Assert.Equal("New description", result.Description);
    }

    [Fact]
    public async Task UpdateAsync_ShouldRejectDuplicateName()
    {
        _repository.Add(new Category
        {
            Id = 1,
            Name = "Electronics"
        });

        _repository.Add(new Category
        {
            Id = 2,
            Name = "Furniture"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().UpdateAsync(
                2,
                new UpdateCategoryDto
                {
                    Name = "Electronics"
                }));
    }

    [Fact]
    public async Task UpdateAsync_ShouldAllowKeepingSameName()
    {
        _repository.Add(new Category
        {
            Id = 1,
            Name = "Electronics"
        });

        var result = await CreateService().UpdateAsync(
            1,
            new UpdateCategoryDto
            {
                Name = "Electronics"
            });

        Assert.NotNull(result);
        Assert.Equal("Electronics", result.Name);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNullWhenNotFound()
    {
        var result = await CreateService().UpdateAsync(
            999,
            new UpdateCategoryDto
            {
                Name = "Electronics"
            });

        Assert.Null(result);
    }

    [Fact]
    public async Task DeactivateAsync_ShouldDeactivateCategory()
    {
        var category = new Category
        {
            Id = 1,
            Name = "Electronics",
            IsActive = true
        };

        _repository.Add(category);

        var result = await CreateService().DeactivateAsync(1);

        Assert.True(result);
        Assert.False(category.IsActive);
    }

    [Fact]
    public async Task DeactivateAsync_ShouldReturnFalseWhenNotFound()
    {
        var result = await CreateService().DeactivateAsync(999);

        Assert.False(result);
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        private readonly List<Category> _categories = [];
        private int _nextId = 1;

        public void Add(Category category)
        {
            if (category.Id == 0)
                category.Id = _nextId++;

            _categories.Add(category);
        }

        public Task<IReadOnlyList<Category>> GetAllAsync()
        {
            IReadOnlyList<Category> result = _categories
                .OrderBy(c => c.Name)
                .ToList();

            return Task.FromResult(result);
        }

        public Task<Category?> GetByIdAsync(int id)
        {
            return Task.FromResult(
                _categories.FirstOrDefault(c => c.Id == id));
        }

        public Task<bool> NameExistsAsync(
            string name,
            int? excludeCategoryId = null)
        {
            var exists = _categories.Any(c =>
                string.Equals(
                    c.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase) &&
                (!excludeCategoryId.HasValue ||
                 c.Id != excludeCategoryId.Value));

            return Task.FromResult(exists);
        }

        public Task AddAsync(Category category)
        {
            Add(category);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync()
        {
            return Task.CompletedTask;
        }
    }
}
