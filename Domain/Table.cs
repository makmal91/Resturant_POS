using System.Collections.Generic;

namespace POSSystem.Domain;

public class Table : BaseEntity
{
    public int TableNumber { get; set; }
    /// <summary>Display name (e.g. "T-01"). Falls back to TableNumber when empty.</summary>
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public TableStatus Status { get; set; } = TableStatus.Available;
    public string Floor { get; set; } = string.Empty;
    public bool IsQrEnabled { get; set; }

    public virtual Branch Branch { get; set; } = null!;
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
    public virtual ICollection<TableOrder> TableOrders { get; set; } = new List<TableOrder>();
}

public enum TableOrderStatus
{
    Open = 0,
    Held = 1,
    Closed = 2
}

public class TableOrder
{
    public int Id { get; set; }
    public int TableId { get; set; }
    public TableOrderStatus Status { get; set; } = TableOrderStatus.Open;
    public DateTime OpenTime { get; set; } = DateTime.UtcNow;
    public DateTime? CloseTime { get; set; }
    public int? GuestCount { get; set; }
    public string? Notes { get; set; }
    /// <summary>Assigned waiter for this table order (EnableWaiter).</summary>
    public int? WaiterId { get; set; }
    public string? WaiterName { get; set; }
    /// <summary>When this order was created by splitting another order.</summary>
    public int? SplitFromOrderId { get; set; }
    /// <summary>When this order was merged into another, points to the surviving order.</summary>
    public int? MergedIntoOrderId { get; set; }
    /// <summary>Sale invoice that settled this order (set on payment).</summary>
    public int? SaleInvoiceId { get; set; }
    public int BusinessId { get; set; }
    public int BranchId { get; set; }

    public virtual Table Table { get; set; } = null!;
    public virtual TableOrder? SplitFromOrder { get; set; }
    public virtual TableOrder? MergedIntoOrder { get; set; }
    public virtual ICollection<TableOrderItem> Items { get; set; } = new List<TableOrderItem>();
}

public class TableOrderItem
{
    public int Id { get; set; }
    public int TableOrderId { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int? UnitId { get; set; }
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal LineTotal { get; set; }
    public string? ItemNote { get; set; }
    public bool IsDeleted { get; set; }

    public virtual TableOrder TableOrder { get; set; } = null!;
    public virtual Product Product { get; set; } = null!;
    public virtual ProductVariant? Variant { get; set; }
    public virtual ProductUnit? Unit { get; set; }
}
