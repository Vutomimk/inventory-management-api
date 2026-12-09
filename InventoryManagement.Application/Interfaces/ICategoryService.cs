using InventoryManagement.Application.DTOs.Categories;

namespace InventoryManagement.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponseDto>> GetAllAsync();
    Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto);
    Task<bool> DeactivateAsync(int id);
}