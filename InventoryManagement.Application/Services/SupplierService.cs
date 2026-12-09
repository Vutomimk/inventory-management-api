using InventoryManagement.Application.DTOs.Suppliers;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Services;

public class SupplierService(ISupplierRepository repository)
    : ISupplierService
{
    public async Task<IReadOnlyList<SupplierResponseDto>> GetAllAsync()
    {
        var suppliers = await repository.GetAllAsync();

        return suppliers.Select(s => new SupplierResponseDto
        {
            Id = s.Id,
            CompanyName = s.CompanyName,
            ContactName = s.ContactName,
            Email = s.Email,
            Phone = s.Phone,
            Address = s.Address,
            IsActive = s.IsActive,
            ProductCount = s.Products.Count
        }).ToList();
    }

    public async Task<SupplierResponseDto> CreateAsync(CreateSupplierDto dto)
    {
        var supplier = new Supplier
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactName = dto.ContactName?.Trim(),
            Email = dto.Email?.Trim(),
            Phone = dto.Phone?.Trim(),
            Address = dto.Address?.Trim()
        };

        await repository.AddAsync(supplier);

        return new SupplierResponseDto
        {
            Id = supplier.Id,
            CompanyName = supplier.CompanyName,
            ContactName = supplier.ContactName,
            Email = supplier.Email,
            Phone = supplier.Phone,
            Address = supplier.Address,
            IsActive = supplier.IsActive,
            ProductCount = 0
        };
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var supplier = await repository.GetByIdAsync(id);

        if (supplier is null)
            return false;

        supplier.IsActive = false;
        await repository.SaveChangesAsync();

        return true;
    }
}