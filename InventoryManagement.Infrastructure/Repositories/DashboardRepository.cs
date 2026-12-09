using InventoryManagement.Application.DTOs.Dashboard;
using InventoryManagement.Application.DTOs.StockMovements;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Infrastructure.Repositories;

public class DashboardRepository(InventoryDbContext context)
    : IDashboardRepository
{
    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        var products = context.Products.AsNoTracking();

        return new DashboardSummaryDto
        {
            TotalProducts = await products.CountAsync(),

            TotalStockUnits = await products
                .SumAsync(p => (int?)p.QuantityInStock) ?? 0,

            TotalInventoryValue = await products
                .SumAsync(p => (decimal?)(p.UnitPrice * p.QuantityInStock))
                ?? 0m,

            LowStockProducts = await products.CountAsync(
                p => p.QuantityInStock > 0 &&
                     p.QuantityInStock <= p.MinimumStockLevel),

            OutOfStockProducts = await products.CountAsync(
                p => p.QuantityInStock == 0)
        };
    }

    public async Task<IReadOnlyList<CategoryInventoryReportDto>>
        GetCategoryReportAsync()
    {
        return await context.Categories
            .AsNoTracking()
            .Select(c => new CategoryInventoryReportDto
            {
                CategoryId = c.Id,
                CategoryName = c.Name,
                ProductCount = c.Products.Count(),
                TotalStockUnits =
                    c.Products.Sum(p => (int?)p.QuantityInStock) ?? 0,
                InventoryValue =
                    c.Products.Sum(
                        p => (decimal?)(p.UnitPrice * p.QuantityInStock))
                    ?? 0m
            })
            .OrderByDescending(c => c.InventoryValue)
            .ToListAsync();
    }

    public async Task<StockMovementReportDto>
        GetStockMovementReportAsync(
            DateTime? fromUtc,
            DateTime? toUtc,
            int take)
    {
        var query = context.StockMovements
            .AsNoTracking()
            .AsQueryable();

        if (fromUtc.HasValue)
            query = query.Where(m => m.CreatedAtUtc >= fromUtc.Value);

        if (toUtc.HasValue)
            query = query.Where(m => m.CreatedAtUtc <= toUtc.Value);

        var report = new StockMovementReportDto
        {
            FromUtc = fromUtc,
            ToUtc = toUtc,

            TotalMovements = await query.CountAsync(),

            StockInMovements = await query.CountAsync(
                m => m.MovementType == StockMovementType.StockIn),

            StockOutMovements = await query.CountAsync(
                m => m.MovementType == StockMovementType.StockOut),

            AdjustmentMovements = await query.CountAsync(
                m => m.MovementType == StockMovementType.Adjustment),

            TotalUnitsReceived = await query
                .Where(m => m.MovementType == StockMovementType.StockIn)
                .SumAsync(m => (int?)m.QuantityChange) ?? 0,

            TotalUnitsIssued = await query
                .Where(m => m.MovementType == StockMovementType.StockOut)
                .SumAsync(m => (int?)-m.QuantityChange) ?? 0,

            NetAdjustmentQuantity = await query
                .Where(m => m.MovementType == StockMovementType.Adjustment)
                .SumAsync(m => (int?)m.QuantityChange) ?? 0,

            RecentMovements = await query
                .OrderByDescending(m => m.CreatedAtUtc)
                .ThenByDescending(m => m.Id)
                .Take(take)
                .Select(m => new StockMovementResponseDto
                {
                    Id = m.Id,
                    ProductId = m.ProductId,
                    ProductName = m.Product.Name,
                    SKU = m.Product.SKU,
                    MovementType = m.MovementType,
                    QuantityChange = m.QuantityChange,
                    PreviousQuantity = m.PreviousQuantity,
                    NewQuantity = m.NewQuantity,
                    ReferenceNumber = m.ReferenceNumber,
                    Notes = m.Notes,
                    CreatedAtUtc = m.CreatedAtUtc
                })
                .ToListAsync()
        };

        return report;
    }
}