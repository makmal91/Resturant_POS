namespace POSSystem.Domain;

public enum ReturnType
{
    Sale = 1,
    Purchase = 2
}

/// <summary>Goods taken back from a customer, or sent back to a supplier, against one invoice. May be partial.</summary>
public class ReturnNote : BaseEntity
{
    public ReturnType Type { get; set; }
    public string ReturnNo { get; set; } = string.Empty;
    /// <summary>SaleInvoice.Id or Purchase.Id, according to <see cref="Type"/>.</summary>
    public int SourceId { get; set; }
    public string SourceNo { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public int? SupplierId { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public int WarehouseId { get; set; }
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    /// <summary>Part taken off what is still owed on the invoice.</summary>
    public decimal CreditAmount { get; set; }
    /// <summary>Part paid back in cash or bank.</summary>
    public decimal RefundAmount { get; set; }
    public PartyPaymentType RefundMethod { get; set; } = PartyPaymentType.Cash;
    /// <summary>Sale returns only: false when the goods are not fit to sell again.</summary>
    public bool Restocked { get; set; } = true;
    public string? Reason { get; set; }
    public string? CreatedByName { get; set; }

    public virtual ICollection<ReturnNoteItem> Items { get; set; } = new List<ReturnNoteItem>();
}

public class ReturnNoteItem : BaseEntity
{
    public int ReturnNoteId { get; set; }
    /// <summary>SaleInvoiceItem.Id or PurchaseItem.Id.</summary>
    public int SourceItemId { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int UnitId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal BaseQuantity { get; set; }
    public decimal Amount { get; set; }
    public string? BatchNo { get; set; }

    public virtual ReturnNote ReturnNote { get; set; } = null!;
}
