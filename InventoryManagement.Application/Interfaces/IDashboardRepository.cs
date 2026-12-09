using InventoryManagement.Application.DTOs.Dashboard;

namespace InventoryManagement.Application.Interfaces;

public interface IDashboardRepository
{
    Task<DashboardSummaryDto> GetSummaryAsync();

    Task<IReadOnlyList<CategoryInventoryReportDto>>
        GetCategoryReportAsync();

    Task<StockMovementReportDto> GetStockMovementReportAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        int take);
}