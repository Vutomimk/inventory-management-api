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

        return categories.Select(c => new CategoryResponseDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description,
            IsActive = c.IsActive,
            ProductCount = c.Products.Count
        }).ToList();
    }

    public async Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto)
    {
        var name = dto.Name.Trim();

        if (await repository.NameExistsAsync(name))
            throw new InvalidOperationException(
                "A category with this name already exists.");

        var category = new Category
        {
            Name = name,
            Description = dto.Description?.Trim()
        };

        await repository.AddAsync(category);

        return new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            ProductCount = 0
        };
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var category = await repository.GetByIdAsync(id);

        if (category is null)
            return false;

        category.IsActive = false;
        await repository.SaveChangesAsync();

        return true;
    }
}