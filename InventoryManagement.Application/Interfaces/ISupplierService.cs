using InventoryManagement.Application.DTOs.Suppliers;

namespace InventoryManagement.Application.Interfaces;

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierResponseDto>> GetAllAsync();
    Task<SupplierResponseDto> CreateAsync(CreateSupplierDto dto);
    Task<bool> DeactivateAsync(int id);
}