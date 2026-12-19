namespace POSSystem.Domain;

public class KitchenSection : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public virtual Branch Branch { get; set; } = null!;
}

public enum KitchenOrderStatus
{
    Pending = 0,
    Preparing = 1,
    Ready = 2
}

public class KitchenOrder
{
    public int Id { get; set; }
    /// <summary>Sale invoice id when created from POS checkout. Null for table-fired KOTs.</summary>
    public int? OrderId { get; set; }
    /// <summary>Table order id when created from dine-in table flow.</summary>
    public int? TableOrderId { get; set; }
    public string TicketNo { get; set; } = string.Empty;
    public KitchenOrderStatus Status { get; set; } = KitchenOrderStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }

    public virtual SaleInvoice? Order { get; set; }
    public virtual TableOrder? TableOrder { get; set; }
    public virtual ICollection<KitchenOrderItem> Items { get; set; } = new List<KitchenOrderItem>();
}

public class KitchenOrderItem
{
    public int Id { get; set; }
    public int KitchenOrderId { get; set; }
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public string? Notes { get; set; }
    public KitchenOrderStatus Status { get; set; } = KitchenOrderStatus.Pending;

    public virtual KitchenOrder KitchenOrder { get; set; } = null!;
    public virtual Product Product { get; set; } = null!;
}
