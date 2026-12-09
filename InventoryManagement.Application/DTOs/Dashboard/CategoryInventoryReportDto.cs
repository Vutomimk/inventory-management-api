namespace InventoryManagement.Application.DTOs.Dashboard;

public class CategoryInventoryReportDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int ProductCount { get; set; }
    public int TotalStockUnits { get; set; }
    public decimal InventoryValue { get; set; }
}