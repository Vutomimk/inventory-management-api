using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Infrastructure.Repositories;

public class ProductRepository(InventoryDbContext context) : IProductRepository
{
    private IQueryable<Product> ProductQuery() =>
        context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier);

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string? search, decimal? minPrice, decimal? maxPrice,
        bool? inStockOnly, int page, int pageSize)
    {
        var query = ProductQuery();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                p.SKU.Contains(term) ||
                (p.Description != null && p.Description.Contains(term)));
        }

        if (minPrice.HasValue)
            query = query.Where(p => p.UnitPrice >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.UnitPrice <= maxPrice.Value);

        if (inStockOnly.HasValue)
        {
            query = inStockOnly.Value
                ? query.Where(p => p.QuantityInStock > 0)
                : query.Where(p => p.QuantityInStock == 0);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<Product?> GetByIdAsync(int id) =>
        context.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);

    public Task<bool> SkuExistsAsync(string sku, int? excludeProductId = null)
    {
        var query = context.Products.Where(p => p.SKU == sku);

        if (excludeProductId.HasValue)
            query = query.Where(p => p.Id != excludeProductId.Value);

        return query.AnyAsync();
    }

    public async Task AddAsync(Product product)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => context.SaveChangesAsync();

    public async Task DeleteAsync(Product product)
    {
        context.Products.Remove(product);
        await context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Product>> GetLowStockAsync() =>
        await ProductQuery()
            .Where(p => p.QuantityInStock > 0 &&
                        p.QuantityInStock <= p.MinimumStockLevel)
            .OrderBy(p => p.QuantityInStock)
            .ToListAsync();

    public async Task<IReadOnlyList<Product>> GetOutOfStockAsync() =>
        await ProductQuery()
            .Where(p => p.QuantityInStock == 0)
            .OrderBy(p => p.Name)
            .ToListAsync();
}