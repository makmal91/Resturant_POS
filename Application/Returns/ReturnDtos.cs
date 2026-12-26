using POSSystem.Application.Common.DTOs;
using POSSystem.Domain;

namespace POSSystem.Application.Returns;

public class ReturnListQueryDto : PagedListQueryDto
{
}

public class ReturnSourceOptionDto
{
    public int Id { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class ReturnSourceDto : ReturnSourceOptionDto
{
    /// <summary>Still owed on the invoice; a return reduces this before any money is paid back.</summary>
    public decimal BalanceDue { get; set; }
    /// <summary>Value of everything already returned from this invoice.</summary>
    public decimal ReturnedTotal { get; set; }
    public List<ReturnSourceLineDto> Lines { get; set; } = new();
}

public class ReturnSourceLineDto
{
    public int SourceItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public string? BatchNo { get; set; }
    public decimal Quantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal ReturnableQuantity { get; set; }
    /// <summary>What one unit is worth on this invoice, after discounts and with tax.</summary>
    public decimal UnitAmount { get; set; }
}

public class CreateReturnLineDto
{
    public int SourceItemId { get; set; }
    public decimal Quantity { get; set; }
}

public class CreateReturnDto
{
    public int SourceId { get; set; }
    public PartyPaymentType RefundMethod { get; set; } = PartyPaymentType.Cash;
    public bool Restock { get; set; } = true;
    public string? Reason { get; set; }
    public List<CreateReturnLineDto> Items { get; set; } = new();
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public string? CreatedByName { get; set; }
}

public class ReturnNoteDto
{
    public int Id { get; set; }
    public string ReturnNo { get; set; } = string.Empty;
    public string SourceNo { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public string RefundMethod { get; set; } = string.Empty;
    public bool Restocked { get; set; }
    public string? Reason { get; set; }
    public string? CreatedByName { get; set; }
    public List<ReturnNoteLineDto> Items { get; set; } = new();
}

public class ReturnNoteLineDto
{
    public string ProductName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public string? BatchNo { get; set; }
    public decimal Quantity { get; set; }
    /// <summary>The same quantity counted in the product's smallest unit, e.g. 0.8 Strip = 8 Tablet.</summary>
    public decimal BaseQuantity { get; set; }
    public string BaseUnitName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
