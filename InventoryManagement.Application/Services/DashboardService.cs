using InventoryManagement.Application.DTOs.Dashboard;
using InventoryManagement.Application.Interfaces;

namespace InventoryManagement.Application.Services;

public class DashboardService(IDashboardRepository repository)
    : IDashboardService
{
    public Task<DashboardSummaryDto> GetSummaryAsync() =>
        repository.GetSummaryAsync();

    public Task<IReadOnlyList<CategoryInventoryReportDto>>
        GetCategoryReportAsync() =>
        repository.GetCategoryReportAsync();

    public Task<StockMovementReportDto> GetStockMovementReportAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        int take)
    {
        if (fromUtc.HasValue && toUtc.HasValue &&
            fromUtc.Value > toUtc.Value)
        {
            throw new ArgumentException(
                "The fromUtc date cannot be later than the toUtc date.");
        }

        take = Math.Clamp(take, 1, 100);

        return repository.GetStockMovementReportAsync(
            fromUtc, toUtc, take);
    }
}