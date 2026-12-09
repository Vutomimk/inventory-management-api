using InventoryManagement.Application.DTOs.Categories;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Services;

public class CategoryService(ICategoryRepository repository)
    : ICategoryService
{
    public async Task<IReadOnlyList<CategoryResponseDto>> GetAllAsync()
    {
        var categories = await repository.GetAllAsync();

        return categories.Select(MapToResponse).ToList();
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(int id)
    {
        var category = await repository.GetByIdAsync(id);

        return category is null ? null : MapToResponse(category);
    }

    public async Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto)
    {
        var name = NormalizeName(dto.Name);

        if (await repository.NameExistsAsync(name))
        {
            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        var category = new Category
        {
            Name = name,
            Description = NormalizeDescription(dto.Description)
        };

        await repository.AddAsync(category);

        return MapToResponse(category);
    }

    public async Task<CategoryResponseDto?> UpdateAsync(
        int id,
        UpdateCategoryDto dto)
    {
        var category = await repository.GetByIdAsync(id);

        if (category is null)
            return null;

        var name = NormalizeName(dto.Name);

        if (await repository.NameExistsAsync(name, id))
        {
            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        category.Name = name;
        category.Description = NormalizeDescription(dto.Description);

        await repository.SaveChangesAsync();

        return MapToResponse(category);
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var category = await repository.GetByIdAsync(id);

        if (category is null)
            return false;

        if (!category.IsActive)
            return true;

        category.IsActive = false;

        await repository.SaveChangesAsync();

        return true;
    }

    private static string NormalizeName(string? name)
    {
        var normalized = name?.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
            throw new ArgumentException("Category name is required.");

        if (normalized.Length > 100)
            throw new ArgumentException(
                "Category name cannot exceed 100 characters.");

        if (normalized.Length < 2)
            throw new ArgumentException(
                "Category name must contain at least 2 characters.");

        return normalized;
    }

    private static string? NormalizeDescription(string? description)
    {
        var normalized = description?.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
            return null;

        if (normalized.Length > 500)
            throw new ArgumentException(
                "Category description cannot exceed 500 characters.");

        return normalized;
    }

    private static CategoryResponseDto MapToResponse(Category category)
    {
        return new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            ProductCount = category.Products.Count
        };
    }
}
