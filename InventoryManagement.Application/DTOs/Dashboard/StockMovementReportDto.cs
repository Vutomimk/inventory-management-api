using InventoryManagement.Application.DTOs.StockMovements;

namespace InventoryManagement.Application.DTOs.Dashboard;

public class StockMovementReportDto
{
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public int TotalMovements { get; set; }
    public int StockInMovements { get; set; }
    public int StockOutMovements { get; set; }
    public int AdjustmentMovements { get; set; }
    public int TotalUnitsReceived { get; set; }
    public int TotalUnitsIssued { get; set; }
    public int NetAdjustmentQuantity { get; set; }
    public IReadOnlyList<StockMovementResponseDto> RecentMovements { get; set; }
        = [];
}