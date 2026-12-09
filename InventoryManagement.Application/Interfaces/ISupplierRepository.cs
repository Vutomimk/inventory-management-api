using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Interfaces;

public interface ISupplierRepository
{
    Task<IReadOnlyList<Supplier>> GetAllAsync();
    Task<Supplier?> GetByIdAsync(int id);
    Task AddAsync(Supplier supplier);
    Task SaveChangesAsync();
}