
namespace InventoryManagement.Domain.Entities;

public enum StockMovementType
{
    StockIn = 1,
    StockOut = 2,
    Adjustment = 3
}

public class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public StockMovementType MovementType { get; set; }

    // Positive for stock received; negative for stock issued.
    // Adjustments can be positive or negative.
    public int QuantityChange { get; set; }

    public int PreviousQuantity { get; set; }

    public int NewQuantity { get; set; }

    public string? ReferenceNumber { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
