using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Infrastructure.Repositories;

public class SupplierRepository(InventoryDbContext context)
    : ISupplierRepository
{
    public async Task<IReadOnlyList<Supplier>> GetAllAsync()
    {
        return await context.Suppliers
            .Include(s => s.Products)
            .OrderBy(s => s.CompanyName)
            .ToListAsync();
    }

    public Task<Supplier?> GetByIdAsync(int id)
    {
        return context.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task AddAsync(Supplier supplier)
    {
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();
    }

    public Task SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}