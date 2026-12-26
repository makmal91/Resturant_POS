using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Payments.Interfaces;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly POSDbContext _db;
    private readonly IInvoicePaymentRepository _invoicePayments;
    private readonly IGlReportingRepository _glReporting;

    public ReportRepository(
        POSDbContext db,
        IInvoicePaymentRepository invoicePayments,
        IGlReportingRepository glReporting)
    {
        _db = db;
        _invoicePayments = invoicePayments;
        _glReporting = glReporting;
    }

    public async Task<ReportPagedResultDto<SalesReportRowDto>> GetSalesReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var query = _db.SaleInvoices
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.SaleDate >= from
                     && i.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            query = query.Where(i => i.BranchId == filter.BranchId);

        if (filter.CustomerId is > 0)
            query = query.Where(i => i.CustomerId == filter.CustomerId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(i =>
                i.InvoiceNo.ToLower().Contains(term) ||
                (i.Customer != null && i.Customer.Name.ToLower().Contains(term)) ||
                (i.CashierName != null && i.CashierName.ToLower().Contains(term)));
        }

        var projected = query.Select(i => new SalesReportRowDto
        {
            Id = i.Id,
            InvoiceNo = i.InvoiceNo,
            SaleDate = i.SaleDate,
            CustomerId = i.CustomerId,
            CustomerName = i.Customer != null ? i.Customer.Name : "Walk-in",
            SubTotal = i.SubTotal,
            DiscountAmount = i.DiscountAmount,
            TaxAmount = i.TaxAmount,
            GrandTotal = i.GrandTotal,
            PaidAmount = i.PaidAmount,
            BalanceDue = i.GrandTotal - i.PaidAmount,
            PaymentMethod = i.PaymentMethod.ToString(),
            IsCreditSale = i.IsCreditSale,
            CashAmount = i.CashAmount,
            CardAmount = i.CardAmount,
            Status = i.Status.ToString(),
            CashierName = i.CashierName
        });

        projected = ApplySalesSort(projected, filter.SortColumn, filter.IsDescending());

        return await PaginateAsync(projected, pageNumber, pageSize);
    }

    public async Task<ReportPagedResultDto<PurchaseReportRowDto>> GetPurchaseReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var query = _db.Purchases
            .AsNoTracking()
            .Where(p => p.BusinessId == filter.BusinessId
                     && !p.IsDeleted
                     && p.Status == PurchaseStatus.Posted
                     && p.PurchaseDate >= from
                     && p.PurchaseDate < toExclusive);

        if (filter.BranchId > 0)
            query = query.Where(p => p.BranchId == filter.BranchId);

        if (filter.SupplierId is > 0)
            query = query.Where(p => p.SupplierId == filter.SupplierId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(p =>
                p.InvoiceNo.ToLower().Contains(term) ||
                p.Supplier.Name.ToLower().Contains(term));
        }

        var purchaseRows = await query
            .Select(p => new
            {
                p.Id,
                p.InvoiceNo,
                p.PurchaseDate,
                p.SupplierId,
                SupplierName = p.Supplier.Name,
                p.TotalAmount,
                Status = p.Status.ToString(),
                p.IsCreditPurchase,
                p.BranchId
            })
            .ToListAsync();

        var paidTotals = new Dictionary<int, decimal>();
        foreach (var branchGroup in purchaseRows.GroupBy(p => p.BranchId))
        {
            var branchPaid = await _invoicePayments.GetPaidTotalsForPurchasesAsync(
                branchGroup.Select(p => p.Id), filter.BusinessId, branchGroup.Key);
            foreach (var item in branchPaid)
                paidTotals[item.Key] = item.Value;
        }

        var rows = purchaseRows
            .Select(p =>
            {
                var paid = paidTotals.GetValueOrDefault(p.Id);
                return new PurchaseReportRowDto
                {
                    Id = p.Id,
                    InvoiceNo = p.InvoiceNo,
                    PurchaseDate = p.PurchaseDate,
                    SupplierId = p.SupplierId,
                    SupplierName = p.SupplierName,
                    TotalAmount = p.TotalAmount,
                    PaidAmount = paid,
                    BalanceDue = p.TotalAmount - paid,
                    Status = p.Status,
                    IsCreditPurchase = p.IsCreditPurchase
                };
            })
            .AsQueryable();

        rows = ApplyPurchaseSort(rows, filter.SortColumn, filter.IsDescending());

        return PaginateList(rows.ToList(), pageNumber, pageSize);
    }

    public async Task<ReportPagedResultDto<CustomerOutstandingRowDto>> GetCustomerOutstandingReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();

        var customerQuery = _db.Customers
            .AsNoTracking()
            .Where(c => c.BusinessId == filter.BusinessId && !c.IsDeleted && c.AccountId != null);

        if (filter.BranchId > 0)
            customerQuery = customerQuery.Where(c => c.BranchId == filter.BranchId);

        if (filter.CustomerId is > 0)
            customerQuery = customerQuery.Where(c => c.Id == filter.CustomerId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            customerQuery = customerQuery.Where(c =>
                c.Name.ToLower().Contains(term) ||
                c.CustomerCode.ToLower().Contains(term) ||
                (c.Phone != null && c.Phone.Contains(filter.Search!.Trim())));
        }

        var customers = await customerQuery
            .Select(c => new
            {
                c.Id,
                c.CustomerCode,
                c.Name,
                c.Phone,
                c.OpeningBalance,
                AccountId = c.AccountId!.Value,
                c.BranchId,
            })
            .ToListAsync();

        if (customers.Count == 0)
            return PaginateList(new List<CustomerOutstandingRowDto>(), pageNumber, pageSize);

        var accountIds = customers.Select(c => c.AccountId).Distinct().ToList();
        var branchFilter = filter.BranchId > 0 ? filter.BranchId : (int?)null;
        var balances = await _glReporting.GetAccountBalancesAsync(accountIds, creditNormal: false, branchFilter);
        var lastActivity = await _glReporting.GetAccountLastActivityDatesAsync(accountIds, branchFilter);

        var invoiceQuery = _db.SaleInvoices
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.IsCreditSale
                     && i.CustomerId != null);

        if (filter.BranchId > 0)
            invoiceQuery = invoiceQuery.Where(i => i.BranchId == filter.BranchId);

        var invoiceRows = await invoiceQuery
            .Select(inv => new { inv.Id, CustomerId = inv.CustomerId!.Value, inv.GrandTotal, inv.SaleDate, inv.BranchId })
            .ToListAsync();

        var glCharges = await _glReporting.GetPartyDocumentChargesAsync(
            accountIds, GlTransactionType.Sale, branchFilter);

        var paidTotals = new Dictionary<int, decimal>();
        foreach (var branchGroup in invoiceRows.GroupBy(x => x.BranchId))
        {
            var branchPaid = await _invoicePayments.GetPaidTotalsForSaleInvoicesAsync(
                branchGroup.Select(x => x.Id), filter.BusinessId, branchGroup.Key);
            foreach (var item in branchPaid)
                paidTotals[item.Key] = item.Value;
        }

        var invoiceStatsByCustomer = invoiceRows
            .Select(x =>
            {
                var charged = glCharges.GetValueOrDefault(x.Id);
                if (charged <= 0)
                    charged = x.GrandTotal;
                var balance = charged - paidTotals.GetValueOrDefault(x.Id);
                return new { x.CustomerId, Balance = balance, x.SaleDate };
            })
            .Where(x => x.Balance > 0.005m)
            .GroupBy(x => x.CustomerId)
            .ToDictionary(
                g => g.Key,
                g => new PartyInvoiceBalanceAgg
                {
                    PartyId = g.Key,
                    InvoiceBalance = g.Sum(x => x.Balance),
                    OutstandingInvoices = g.Count(),
                    LastDate = g.Max(x => x.SaleDate),
                });

        var rows = customers
            .Select(c =>
            {
                var glBalance = balances.GetValueOrDefault(c.AccountId);
                invoiceStatsByCustomer.TryGetValue(c.Id, out var agg);
                lastActivity.TryGetValue(c.AccountId, out var lastGlDate);
                return new CustomerOutstandingRowDto
                {
                    CustomerId = c.Id,
                    CustomerCode = c.CustomerCode,
                    CustomerName = c.Name,
                    Phone = c.Phone,
                    OpeningBalance = c.OpeningBalance,
                    OutstandingInvoices = agg?.OutstandingInvoices ?? 0,
                    InvoiceOutstanding = agg?.InvoiceBalance ?? 0,
                    OutstandingAmount = glBalance,
                    LastSaleDate = lastGlDate != default ? lastGlDate : agg?.LastDate,
                };
            })
            .Where(r => Math.Abs(r.OutstandingAmount) > 0.005m)
            .AsQueryable();

        rows = ApplyCustomerOutstandingSort(rows, filter.SortColumn, filter.IsDescending());

        return PaginateList(rows.ToList(), pageNumber, pageSize);
    }

    public async Task<ReportPagedResultDto<SupplierPayableRowDto>> GetSupplierPayableReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();

        var supplierQuery = _db.Suppliers
            .AsNoTracking()
            .Where(s => s.BusinessId == filter.BusinessId && !s.IsDeleted && s.AccountId != null);

        if (filter.BranchId > 0)
            supplierQuery = supplierQuery.Where(s => s.BranchId == filter.BranchId);

        if (filter.SupplierId is > 0)
            supplierQuery = supplierQuery.Where(s => s.Id == filter.SupplierId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            supplierQuery = supplierQuery.Where(s =>
                s.Name.ToLower().Contains(term) ||
                s.SupplierCode.ToLower().Contains(term) ||
                s.Phone.Contains(filter.Search!.Trim()));
        }

        var suppliers = await supplierQuery
            .Select(s => new
            {
                s.Id,
                s.SupplierCode,
                s.Name,
                s.Phone,
                AccountId = s.AccountId!.Value,
                s.BranchId,
            })
            .ToListAsync();

        if (suppliers.Count == 0)
            return PaginateList(new List<SupplierPayableRowDto>(), pageNumber, pageSize);

        var accountIds = suppliers.Select(s => s.AccountId).Distinct().ToList();
        var branchFilter = filter.BranchId > 0 ? filter.BranchId : (int?)null;
        var balances = await _glReporting.GetAccountBalancesAsync(accountIds, creditNormal: true, branchFilter);
        var lastActivity = await _glReporting.GetAccountLastActivityDatesAsync(accountIds, branchFilter);

        var purchaseQuery = _db.Purchases
            .AsNoTracking()
            .Where(p => p.BusinessId == filter.BusinessId
                     && !p.IsDeleted
                     && p.Status == PurchaseStatus.Posted
                     && p.IsCreditPurchase);

        if (filter.BranchId > 0)
            purchaseQuery = purchaseQuery.Where(p => p.BranchId == filter.BranchId);

        var purchaseRows = await purchaseQuery
            .Select(pur => new { pur.Id, pur.SupplierId, pur.TotalAmount, pur.PurchaseDate, pur.BranchId })
            .ToListAsync();

        var glCharges = await _glReporting.GetPartyDocumentChargesAsync(
            accountIds, GlTransactionType.Purchase, branchFilter);

        var paidTotals = new Dictionary<int, decimal>();
        foreach (var branchGroup in purchaseRows.GroupBy(p => p.BranchId))
        {
            var branchPaid = await _invoicePayments.GetPaidTotalsForPurchasesAsync(
                branchGroup.Select(p => p.Id), filter.BusinessId, branchGroup.Key);
            foreach (var item in branchPaid)
                paidTotals[item.Key] = item.Value;
        }

        var invoiceStatsBySupplier = purchaseRows
            .Select(p =>
            {
                var charged = glCharges.GetValueOrDefault(p.Id);
                if (charged <= 0)
                    charged = p.TotalAmount;
                var balance = charged - paidTotals.GetValueOrDefault(p.Id);
                return new { p.SupplierId, Balance = balance, p.PurchaseDate };
            })
            .Where(x => x.Balance > 0.005m)
            .GroupBy(x => x.SupplierId)
            .ToDictionary(
                g => g.Key,
                g => new PartyInvoiceBalanceAgg
                {
                    PartyId = g.Key,
                    InvoiceBalance = g.Sum(x => x.Balance),
                    OutstandingInvoices = g.Count(),
                    LastDate = g.Max(x => x.PurchaseDate),
                });

        var rows = suppliers
            .Select(s =>
            {
                var glBalance = balances.GetValueOrDefault(s.AccountId);
                invoiceStatsBySupplier.TryGetValue(s.Id, out var agg);
                lastActivity.TryGetValue(s.AccountId, out var lastGlDate);
                return new SupplierPayableRowDto
                {
                    SupplierId = s.Id,
                    SupplierCode = s.SupplierCode,
                    SupplierName = s.Name,
                    Phone = s.Phone,
                    OutstandingInvoices = agg?.OutstandingInvoices ?? 0,
                    InvoicePayable = agg?.InvoiceBalance ?? 0,
                    PayableAmount = glBalance,
                    LastPurchaseDate = lastGlDate != default ? lastGlDate : agg?.LastDate,
                };
            })
            .Where(r => Math.Abs(r.PayableAmount) > 0.005m)
            .AsQueryable();

        rows = ApplySupplierPayableSort(rows, filter.SortColumn, filter.IsDescending());

        return PaginateList(rows.ToList(), pageNumber, pageSize);
    }

    public async Task<ProfitLossReportPagedResultDto> GetProfitLossReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var adjustmentByDay = await GetStockAdjustmentByDayAsync(filter, from, toExclusive);
        var rows = await BuildProfitLossDailyRowsAsync(filter, from, toExclusive, adjustmentByDay);
        rows = ApplyProfitLossGroupBy(rows, filter.GroupBy);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            rows = rows.Where(r => r.Date.ToString("yyyy-MM-dd").Contains(term)
                              || r.Date.ToString("yyyy-MM").Contains(term)).ToList();
        }

        rows = ApplyProfitLossSort(rows, filter.SortColumn, filter.IsDescending());

        var summary = BuildProfitLossSummary(rows);
        summary.StockAdjustmentGain = adjustmentByDay.Values.Sum(x => x.Gain);
        summary.StockAdjustmentLoss = adjustmentByDay.Values.Sum(x => x.Loss);

        var totalRecords = rows.Count;
        var paged = rows
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var result = ReportPagedResultDto<ProfitLossRowDto>.Create(paged, totalRecords, pageNumber, pageSize);
        return new ProfitLossReportPagedResultDto
        {
            Data = result.Data,
            TotalRecords = result.TotalRecords,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize,
            TotalPages = result.TotalPages,
            Summary = summary,
        };
    }

    public async Task<ProfitLossStatementDto> GetProfitLossStatementAsync(ReportFilterDto filter)
    {
        var (from, toExclusive) = filter.ResolveDateRange();
        var (fromDay, toDay) = filter.ResolveDays();

        var adjustmentByDay = await GetStockAdjustmentByDayAsync(filter, from, toExclusive);
        var rows = await BuildProfitLossDailyRowsAsync(filter, from, toExclusive, adjustmentByDay);
        var summary = BuildProfitLossSummary(rows);

        var expenseQuery = _db.Expenses
            .AsNoTracking()
            .Where(e => e.BusinessId == filter.BusinessId
                     && !e.IsDeleted
                     && e.ExpenseDate >= from
                     && e.ExpenseDate < toExclusive);

        if (filter.BranchId > 0)
            expenseQuery = expenseQuery.Where(e => e.BranchId == filter.BranchId);

        var expenseLines = await expenseQuery
            .GroupBy(e => new { e.ExpenseCategoryId, CategoryName = e.ExpenseCategory.Name })
            .Select(g => new ProfitLossExpenseLineDto
            {
                CategoryId = g.Key.ExpenseCategoryId,
                CategoryName = g.Key.CategoryName,
                Amount = g.Sum(x => x.Amount),
            })
            .ToListAsync();

        var stockAdjustmentLoss = adjustmentByDay.Values.Sum(x => x.Loss);
        var stockAdjustmentGain = adjustmentByDay.Values.Sum(x => x.Gain);

        if (stockAdjustmentLoss > 0)
        {
            expenseLines.Add(new ProfitLossExpenseLineDto
            {
                CategoryId = 0,
                CategoryName = "Stock Adjustment (Loss)",
                Amount = stockAdjustmentLoss,
            });
        }

        expenseLines = expenseLines
            .OrderByDescending(x => x.Amount)
            .ThenBy(x => x.CategoryName)
            .ToList();

        summary.StockAdjustmentGain = stockAdjustmentGain;
        summary.StockAdjustmentLoss = stockAdjustmentLoss;

        var branchName = filter.BranchId > 0
            ? await _db.Branches.AsNoTracking()
                .Where(b => b.Id == filter.BranchId)
                .Select(b => b.Name)
                .FirstOrDefaultAsync() ?? "Unknown"
            : "All Branches";

        return new ProfitLossStatementDto
        {
            BranchId = filter.BranchId,
            BranchName = branchName,
            FromDate = fromDay,
            ToDate = toDay,
            Summary = summary,
            ExpenseLines = expenseLines,
        };
    }

    private async Task<List<ProfitLossRowDto>> BuildProfitLossDailyRowsAsync(
        ReportFilterDto filter, DateTime from, DateTime toExclusive,
        Dictionary<DateTime, (decimal Gain, decimal Loss)>? adjustmentByDay = null)
    {
        var salesQuery = _db.SaleInvoices
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.SaleDate >= from
                     && i.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            salesQuery = salesQuery.Where(i => i.BranchId == filter.BranchId);

        var salesByDay = await salesQuery
            .GroupBy(i => i.SaleDate.AddMinutes(BusinessTime.OffsetMinutes).Date)
            .Select(g => new
            {
                Date = g.Key,
                Revenue = g.Sum(x => x.GrandTotal),
                Discounts = g.Sum(x => x.DiscountAmount),
                Tax = g.Sum(x => x.TaxAmount),
                SalesCount = g.Count()
            })
            .ToListAsync();

        var cogsQuery = _db.SaleInvoiceItems
            .AsNoTracking()
            .Where(item => item.BusinessId == filter.BusinessId
                        && !item.IsDeleted
                        && item.SaleInvoice.Status == SaleInvoiceStatus.Completed
                        && item.SaleInvoice.SaleDate >= from
                        && item.SaleInvoice.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            cogsQuery = cogsQuery.Where(item => item.BranchId == filter.BranchId);

        var cogsByDay = await cogsQuery
            .GroupBy(item => item.SaleInvoice.SaleDate.AddMinutes(BusinessTime.OffsetMinutes).Date)
            .Select(g => new
            {
                Date = g.Key,
                CostOfGoodsSold = g.Sum(x => x.BaseQuantity * x.Product.CostPrice)
            })
            .ToListAsync();

        // The GL (what was actually posted at the batch/purchase cost) is the source of truth for COGS,
        // and it is what the dashboard shows. Product.CostPrice is only the current cost, so use it
        // as a fallback when no COGS postings exist.
        var cogsAccountId = await _db.GlAccounts.AsNoTracking()
            .Where(a => !a.IsDeleted && a.IsActive && a.Name == GlAccountDefaults.CostOfGoodsSold)
            .Select(a => (int?)a.Id)
            .FirstOrDefaultAsync();
        if (cogsAccountId.HasValue)
        {
            var glCogsQuery = _db.GlTransactions.AsNoTracking()
                .Where(t => t.IsActive && t.AccountId == cogsAccountId.Value
                            && t.Date >= from && t.Date < toExclusive);
            if (filter.BranchId > 0)
                glCogsQuery = glCogsQuery.Where(t => t.BranchId == filter.BranchId);

            var glCogs = await glCogsQuery
                .GroupBy(t => t.Date.AddMinutes(BusinessTime.OffsetMinutes).Date)
                .Select(g => new { Date = g.Key, CostOfGoodsSold = g.Sum(x => x.DebitAmount - x.CreditAmount) })
                .ToListAsync();

            if (glCogs.Count > 0)
                cogsByDay = glCogs;
        }

        var expenseQuery = _db.Expenses
            .AsNoTracking()
            .Where(e => e.BusinessId == filter.BusinessId
                     && !e.IsDeleted
                     && e.ExpenseDate >= from
                     && e.ExpenseDate < toExclusive);

        if (filter.BranchId > 0)
            expenseQuery = expenseQuery.Where(e => e.BranchId == filter.BranchId);

        var expensesByDay = await expenseQuery
            .GroupBy(e => e.ExpenseDate.Date)
            .Select(g => new { Date = g.Key, Expenses = g.Sum(x => x.Amount) })
            .ToListAsync();

        var cogsMap = cogsByDay.ToDictionary(x => x.Date, x => x.CostOfGoodsSold);
        var expenseMap = expensesByDay.ToDictionary(x => x.Date, x => x.Expenses);

        var rows = salesByDay
            .Select(s =>
            {
                cogsMap.TryGetValue(s.Date, out var cogs);
                expenseMap.TryGetValue(s.Date, out var expenses);
                var grossProfit = s.Revenue - cogs;
                return new ProfitLossRowDto
                {
                    Date = s.Date,
                    Revenue = s.Revenue,
                    Discounts = s.Discounts,
                    Tax = s.Tax,
                    CostOfGoodsSold = cogs,
                    GrossProfit = grossProfit,
                    Expenses = expenses,
                    NetProfit = grossProfit - expenses,
                    SalesCount = s.SalesCount
                };
            })
            .Concat(expensesByDay
                .Where(e => salesByDay.All(s => s.Date != e.Date))
                .Select(e =>
                {
                    cogsMap.TryGetValue(e.Date, out var cogs);
                    return new ProfitLossRowDto
                    {
                        Date = e.Date,
                        Revenue = 0m,
                        Discounts = 0m,
                        Tax = 0m,
                        CostOfGoodsSold = cogs,
                        GrossProfit = -cogs,
                        Expenses = e.Expenses,
                        NetProfit = -cogs - e.Expenses,
                        SalesCount = 0
                    };
                }))
            .Concat(cogsByDay
                .Where(c => salesByDay.All(s => s.Date != c.Date) && expensesByDay.All(e => e.Date != c.Date))
                .Select(c => new ProfitLossRowDto
                {
                    Date = c.Date,
                    Revenue = 0m,
                    Discounts = 0m,
                    Tax = 0m,
                    CostOfGoodsSold = c.CostOfGoodsSold,
                    GrossProfit = -c.CostOfGoodsSold,
                    Expenses = 0m,
                    NetProfit = -c.CostOfGoodsSold,
                    SalesCount = 0
                }))
            .ToList();

        adjustmentByDay ??= await GetStockAdjustmentByDayAsync(filter, from, toExclusive);
        MergeStockAdjustmentsIntoProfitLossRows(rows, adjustmentByDay);

        await SubtractSaleReturnsAsync(rows, filter, from, toExclusive);

        // Cash count differences are not Expense records; a shortage adds to expenses, an excess reduces them.
        MergeStockAdjustmentsIntoProfitLossRows(rows, await GetCashAdjustmentByDayAsync(filter, from, toExclusive));

        return rows;
    }

    private async Task<Dictionary<DateTime, (decimal Gain, decimal Loss)>> GetStockAdjustmentByDayAsync(
        ReportFilterDto filter, DateTime from, DateTime toExclusive)
    {
        var query = _db.StockAdjustmentLines
            .AsNoTracking()
            .Where(l => !l.IsDeleted
                     && l.StockAdjustment.BusinessId == filter.BusinessId
                     && !l.StockAdjustment.IsDeleted
                     && !l.StockAdjustment.IsReversed
                     && l.StockAdjustment.AdjustmentDate >= from
                     && l.StockAdjustment.AdjustmentDate < toExclusive);

        if (filter.BranchId > 0)
            query = query.Where(l => l.StockAdjustment.BranchId == filter.BranchId);

        var lines = await query
            .Select(l => new
            {
                l.StockAdjustment.AdjustmentDate,
                l.BaseQuantity,
                l.TotalCost,
            })
            .ToListAsync();

        return lines
            .GroupBy(l => BusinessTime.DayOf(l.AdjustmentDate))
            .ToDictionary(
                g => g.Key,
                g => (
                    Gain: g.Where(x => x.BaseQuantity > 0).Sum(x => x.TotalCost),
                    Loss: g.Where(x => x.BaseQuantity < 0).Sum(x => x.TotalCost)));
    }

    private async Task SubtractSaleReturnsAsync(
        List<ProfitLossRowDto> rows, ReportFilterDto filter, DateTime from, DateTime toExclusive)
    {
        var query = _db.ReturnNotes.AsNoTracking()
            .Where(n => n.BusinessId == filter.BusinessId && !n.IsDeleted && n.Type == ReturnType.Sale
                        && n.ReturnDate >= from && n.ReturnDate < toExclusive);
        if (filter.BranchId > 0)
            query = query.Where(n => n.BranchId == filter.BranchId);

        var days = await query
            .GroupBy(n => n.ReturnDate.AddMinutes(BusinessTime.OffsetMinutes).Date)
            .Select(g => new { Date = g.Key, Value = g.Sum(x => x.TotalAmount) })
            .ToListAsync();

        foreach (var day in days)
        {
            var row = rows.FirstOrDefault(r => r.Date == day.Date);
            if (row == null)
                rows.Add(row = new ProfitLossRowDto { Date = day.Date });
            row.Revenue -= day.Value;
            row.GrossProfit -= day.Value;
            row.NetProfit -= day.Value;
        }
    }

    private async Task<Dictionary<DateTime, (decimal Gain, decimal Loss)>> GetCashAdjustmentByDayAsync(
        ReportFilterDto filter, DateTime from, DateTime toExclusive)
    {
        var query = _db.GlTransactions.AsNoTracking()
            .Where(t => t.IsActive && t.Account.Name == GlAccountDefaults.CashAdjustment
                        && t.Date >= from && t.Date < toExclusive);
        if (filter.BranchId > 0)
            query = query.Where(t => t.BranchId == filter.BranchId);

        var days = await query
            .GroupBy(t => t.Date.AddMinutes(BusinessTime.OffsetMinutes).Date)
            .Select(g => new { Date = g.Key, Net = g.Sum(x => x.DebitAmount - x.CreditAmount) })
            .ToListAsync();

        return days.ToDictionary(d => d.Date, d => (Gain: 0m, Loss: d.Net));
    }

    private static void MergeStockAdjustmentsIntoProfitLossRows(
        List<ProfitLossRowDto> rows,
        Dictionary<DateTime, (decimal Gain, decimal Loss)> adjustmentByDay)
    {
        if (adjustmentByDay.Count == 0)
            return;

        var rowByDate = rows.ToDictionary(r => r.Date);

        foreach (var (date, adj) in adjustmentByDay)
        {
            if (adj.Gain == 0 && adj.Loss == 0)
                continue;

            if (rowByDate.TryGetValue(date, out var row))
            {
                row.Revenue += adj.Gain;
                row.Expenses += adj.Loss;
                row.GrossProfit = row.Revenue - row.CostOfGoodsSold;
                row.NetProfit = row.GrossProfit - row.Expenses;
            }
            else
            {
                rows.Add(new ProfitLossRowDto
                {
                    Date = date,
                    Revenue = adj.Gain,
                    Discounts = 0m,
                    Tax = 0m,
                    CostOfGoodsSold = 0m,
                    GrossProfit = adj.Gain,
                    Expenses = adj.Loss,
                    NetProfit = adj.Gain - adj.Loss,
                    SalesCount = 0,
                });
            }
        }

        rows.Sort((a, b) => a.Date.CompareTo(b.Date));
    }

    private static ProfitLossReportSummaryDto BuildProfitLossSummary(List<ProfitLossRowDto> rows) =>
        new()
        {
            TotalRevenue = rows.Sum(r => r.Revenue),
            TotalDiscounts = rows.Sum(r => r.Discounts),
            TotalTax = rows.Sum(r => r.Tax),
            TotalCostOfGoodsSold = rows.Sum(r => r.CostOfGoodsSold),
            TotalGrossProfit = rows.Sum(r => r.GrossProfit),
            TotalExpenses = rows.Sum(r => r.Expenses),
            TotalNetProfit = rows.Sum(r => r.NetProfit),
            TotalSalesCount = rows.Sum(r => r.SalesCount),
        };

    private static List<ProfitLossRowDto> ApplyProfitLossGroupBy(List<ProfitLossRowDto> rows, string? groupBy)
    {
        return (groupBy ?? "day").ToLowerInvariant() switch
        {
            "month" => rows
                .GroupBy(r => new DateTime(r.Date.Year, r.Date.Month, 1))
                .Select(g => new ProfitLossRowDto
                {
                    Date = g.Key,
                    Revenue = g.Sum(r => r.Revenue),
                    Discounts = g.Sum(r => r.Discounts),
                    Tax = g.Sum(r => r.Tax),
                    CostOfGoodsSold = g.Sum(r => r.CostOfGoodsSold),
                    GrossProfit = g.Sum(r => r.GrossProfit),
                    Expenses = g.Sum(r => r.Expenses),
                    NetProfit = g.Sum(r => r.NetProfit),
                    SalesCount = g.Sum(r => r.SalesCount),
                })
                .ToList(),
            "year" => rows
                .GroupBy(r => new DateTime(r.Date.Year, 1, 1))
                .Select(g => new ProfitLossRowDto
                {
                    Date = g.Key,
                    Revenue = g.Sum(r => r.Revenue),
                    Discounts = g.Sum(r => r.Discounts),
                    Tax = g.Sum(r => r.Tax),
                    CostOfGoodsSold = g.Sum(r => r.CostOfGoodsSold),
                    GrossProfit = g.Sum(r => r.GrossProfit),
                    Expenses = g.Sum(r => r.Expenses),
                    NetProfit = g.Sum(r => r.NetProfit),
                    SalesCount = g.Sum(r => r.SalesCount),
                })
                .ToList(),
            _ => rows,
        };
    }

    public async Task<ProductWiseSalesReportPagedResultDto> GetProductWiseSalesReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var itemQuery = _db.SaleInvoiceItems
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && !i.SaleInvoice.IsDeleted
                     && i.SaleInvoice.Status == SaleInvoiceStatus.Completed
                     && i.SaleInvoice.SaleDate >= from
                     && i.SaleInvoice.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            itemQuery = itemQuery.Where(i => i.BranchId == filter.BranchId);

        if (filter.ProductId is > 0)
            itemQuery = itemQuery.Where(i => i.ProductId == filter.ProductId);

        if (filter.CategoryId is > 0)
            itemQuery = itemQuery.Where(i => i.Product.CategoryId == filter.CategoryId);

        if (filter.SubCategoryId is > 0)
            itemQuery = itemQuery.Where(i => i.Product.SubCategoryId == filter.SubCategoryId);

        if (filter.BrandId is > 0)
            itemQuery = itemQuery.Where(i => i.Product.BrandId == filter.BrandId);

        var totalInvoices = await itemQuery
            .Select(i => i.SaleInvoiceId)
            .Distinct()
            .CountAsync();

        var grouped = itemQuery
            .GroupBy(i => new
            {
                i.ProductId,
                i.Product.ProductName,
                i.Product.ProductCode,
                i.Product.SKU,
                i.Product.CategoryId,
                CategoryName = i.Product.Category.Name,
                i.Product.SubCategoryId,
                SubCategoryName = i.Product.SubCategory != null ? i.Product.SubCategory.Name : null,
                i.Product.BrandId,
                BrandName = i.Product.Brand != null ? i.Product.Brand.Name : null,
            })
            .Select(g => new ProductWiseSalesReportRowDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                ProductCode = g.Key.ProductCode,
                Sku = g.Key.SKU,
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.CategoryName,
                SubCategoryId = g.Key.SubCategoryId,
                SubCategoryName = g.Key.SubCategoryName,
                BrandId = g.Key.BrandId,
                BrandName = g.Key.BrandName,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalBaseQuantity = g.Sum(x => x.BaseQuantity),
                TotalAmount = g.Sum(x => x.LineTotal),
                TotalDiscount = g.Sum(x => x.DiscountAmount),
                TotalTax = g.Sum(x => x.TaxAmount),
                TotalCost = g.Sum(x => x.BaseQuantity * x.Product.CostPrice),
                GrossProfit = g.Sum(x => x.LineTotal) - g.Sum(x => x.BaseQuantity * x.Product.CostPrice),
                InvoiceCount = g.Select(x => x.SaleInvoiceId).Distinct().Count(),
            });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            grouped = grouped.Where(r =>
                r.ProductName.ToLower().Contains(term) ||
                r.ProductCode.ToLower().Contains(term) ||
                r.Sku.ToLower().Contains(term) ||
                r.CategoryName.ToLower().Contains(term) ||
                (r.SubCategoryName != null && r.SubCategoryName.ToLower().Contains(term)) ||
                (r.BrandName != null && r.BrandName.ToLower().Contains(term)));
        }

        var summaryRow = await grouped
            .GroupBy(_ => 1)
            .Select(g => new ProductWiseSalesReportSummaryDto
            {
                TotalProducts = g.Count(),
                TotalQuantity = g.Sum(x => x.TotalQuantity),
                TotalAmount = g.Sum(x => x.TotalAmount),
                TotalDiscount = g.Sum(x => x.TotalDiscount),
                TotalTax = g.Sum(x => x.TotalTax),
                TotalCost = g.Sum(x => x.TotalCost),
                GrossProfit = g.Sum(x => x.GrossProfit),
                TotalInvoices = totalInvoices,
            })
            .FirstOrDefaultAsync() ?? new ProductWiseSalesReportSummaryDto { TotalInvoices = totalInvoices };

        grouped = ApplyProductWiseSalesSort(grouped, filter.SortColumn, filter.IsDescending());
        var paged = await PaginateAsync(grouped, pageNumber, pageSize);

        return new ProductWiseSalesReportPagedResultDto
        {
            Data = paged.Data,
            TotalRecords = paged.TotalRecords,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalPages = paged.TotalPages,
            Summary = summaryRow,
        };
    }

    public async Task<ReportPagedResultDto<TableWiseSalesReportRowDto>> GetTableWiseSalesReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var query = _db.SaleInvoices
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.TableOrderId != null
                     && i.SaleDate >= from
                     && i.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            query = query.Where(i => i.BranchId == filter.BranchId);

        var grouped = query
            .Where(i => i.TableOrder != null)
            .GroupBy(i => new
            {
                TableId = i.TableOrder!.TableId,
                TableNumber = i.TableOrder.Table.TableNumber,
                TableName = i.TableOrder.Table.Name,
                Floor = i.TableOrder.Table.Floor
            })
            .Select(g => new TableWiseSalesReportRowDto
            {
                TableId = g.Key.TableId,
                TableNumber = g.Key.TableNumber,
                TableName = string.IsNullOrWhiteSpace(g.Key.TableName)
                    ? $"T-{g.Key.TableNumber}"
                    : g.Key.TableName,
                Floor = g.Key.Floor ?? string.Empty,
                OrderCount = g.Select(x => x.TableOrderId).Distinct().Count(),
                InvoiceCount = g.Count(),
                SubTotal = g.Sum(x => x.SubTotal),
                DiscountAmount = g.Sum(x => x.DiscountAmount),
                TaxAmount = g.Sum(x => x.TaxAmount),
                GrandTotal = g.Sum(x => x.GrandTotal),
                PaidAmount = g.Sum(x => x.PaidAmount),
            });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            grouped = grouped.Where(r =>
                r.TableName.ToLower().Contains(term) ||
                r.Floor.ToLower().Contains(term));
        }

        grouped = (filter.SortColumn ?? "grandTotal").ToLowerInvariant() switch
        {
            "tablename" or "table" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.TableName)
                : grouped.OrderBy(r => r.TableName),
            "tablenumber" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.TableNumber)
                : grouped.OrderBy(r => r.TableNumber),
            "invoicecount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.InvoiceCount)
                : grouped.OrderBy(r => r.InvoiceCount),
            "ordercount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.OrderCount)
                : grouped.OrderBy(r => r.OrderCount),
            _ => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.GrandTotal)
                : grouped.OrderBy(r => r.GrandTotal),
        };

        return await PaginateAsync(grouped, pageNumber, pageSize);
    }

    public async Task<ReportPagedResultDto<KitchenItemSalesReportRowDto>> GetKitchenItemSalesReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var itemQuery = _db.SaleInvoiceItems
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && !i.SaleInvoice.IsDeleted
                     && i.SaleInvoice.Status == SaleInvoiceStatus.Completed
                     && i.Product.IsKitchenItem == true
                     && i.SaleInvoice.SaleDate >= from
                     && i.SaleInvoice.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            itemQuery = itemQuery.Where(i => i.BranchId == filter.BranchId);

        var grouped = itemQuery
            .GroupBy(i => new
            {
                i.ProductId,
                i.Product.ProductName,
                i.Product.ProductCode,
                KitchenSection = i.Product.KitchenSection != null ? i.Product.KitchenSection.Name : null
            })
            .Select(g => new KitchenItemSalesReportRowDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                ProductCode = g.Key.ProductCode,
                KitchenSection = g.Key.KitchenSection,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalAmount = g.Sum(x => x.LineTotal),
                InvoiceCount = g.Select(x => x.SaleInvoiceId).Distinct().Count(),
            });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            grouped = grouped.Where(r =>
                r.ProductName.ToLower().Contains(term) ||
                r.ProductCode.ToLower().Contains(term) ||
                (r.KitchenSection != null && r.KitchenSection.ToLower().Contains(term)));
        }

        grouped = (filter.SortColumn ?? "totalQuantity").ToLowerInvariant() switch
        {
            "productname" or "product" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.ProductName)
                : grouped.OrderBy(r => r.ProductName),
            "totalamount" or "amount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.TotalAmount)
                : grouped.OrderBy(r => r.TotalAmount),
            "invoicecount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.InvoiceCount)
                : grouped.OrderBy(r => r.InvoiceCount),
            _ => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.TotalQuantity)
                : grouped.OrderBy(r => r.TotalQuantity),
        };

        return await PaginateAsync(grouped, pageNumber, pageSize);
    }

    public async Task<ReportPagedResultDto<WaiterWiseSalesReportRowDto>> GetWaiterWiseSalesReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var query = _db.SaleInvoices
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.SaleDate >= from
                     && i.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            query = query.Where(i => i.BranchId == filter.BranchId);

        // Group by assigned waiter (not cashier / logged-in user).
        var grouped = query
            .GroupBy(i => string.IsNullOrWhiteSpace(i.WaiterName) ? "Unassigned" : i.WaiterName!.Trim())
            .Select(g => new WaiterWiseSalesReportRowDto
            {
                WaiterName = g.Key,
                InvoiceCount = g.Count(),
                SubTotal = g.Sum(x => x.SubTotal),
                DiscountAmount = g.Sum(x => x.DiscountAmount),
                TaxAmount = g.Sum(x => x.TaxAmount),
                GrandTotal = g.Sum(x => x.GrandTotal),
                PaidAmount = g.Sum(x => x.PaidAmount),
                CashAmount = g.Sum(x => x.CashAmount),
                CardAmount = g.Sum(x => x.CardAmount),
            });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            grouped = grouped.Where(r => r.WaiterName.ToLower().Contains(term));
        }

        grouped = (filter.SortColumn ?? "grandTotal").ToLowerInvariant() switch
        {
            "waitername" or "waiter" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.WaiterName)
                : grouped.OrderBy(r => r.WaiterName),
            "invoicecount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.InvoiceCount)
                : grouped.OrderBy(r => r.InvoiceCount),
            _ => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.GrandTotal)
                : grouped.OrderBy(r => r.GrandTotal),
        };

        return await PaginateAsync(grouped, pageNumber, pageSize);
    }

    public async Task<ExpiryReportPagedResultDto> GetExpiryReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();
        var today = BusinessTime.Today;

        var query = _db.ProductBatches
            .AsNoTracking()
            .Where(b => b.BusinessId == filter.BusinessId
                     && b.ExpiryDate != null
                     && b.Qty > 0
                     && b.ExpiryDate >= from
                     && b.ExpiryDate < toExclusive);

        if (filter.BranchId > 0)
            query = query.Where(b => b.BranchId == filter.BranchId);

        if (filter.ProductId is > 0)
            query = query.Where(b => b.ProductId == filter.ProductId);

        var projected = query.Select(b => new
        {
            b.Id,
            b.ProductId,
            ProductName = b.Product.ProductName,
            ProductCode = b.Product.ProductCode,
            b.BatchNo,
            b.ExpiryDate,
            b.Qty,
            b.WarehouseId,
            WarehouseName = b.Warehouse.Name,
            b.SaleRate,
            b.PurchaseRate,
        });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            projected = projected.Where(r =>
                r.ProductName.ToLower().Contains(term) ||
                r.ProductCode.ToLower().Contains(term) ||
                r.BatchNo.ToLower().Contains(term));
        }

        // Totals cover every row of the filter (all pages), split by expiry status.
        var nearLimit = today.AddDays(30);
        var expiredRows = projected.Where(r => r.ExpiryDate < today);
        var nearRows = projected.Where(r => r.ExpiryDate >= today && r.ExpiryDate <= nearLimit);
        var validRows = projected.Where(r => r.ExpiryDate > nearLimit);
        var summary = new ExpiryReportSummaryDto
        {
            ExpiredBatches = await expiredRows.CountAsync(),
            ExpiredQty = await expiredRows.SumAsync(r => (decimal?)r.Qty) ?? 0m,
            ExpiredValue = await expiredRows.SumAsync(r => (decimal?)(r.Qty * r.PurchaseRate)) ?? 0m,
            NearExpiryBatches = await nearRows.CountAsync(),
            NearExpiryValue = await nearRows.SumAsync(r => (decimal?)(r.Qty * r.PurchaseRate)) ?? 0m,
            ValidBatches = await validRows.CountAsync(),
            ValidValue = await validRows.SumAsync(r => (decimal?)(r.Qty * r.PurchaseRate)) ?? 0m,
        };
        summary.TotalValue = summary.ExpiredValue + summary.NearExpiryValue + summary.ValidValue;

        projected = (filter.SortColumn ?? "expiryDate").ToLowerInvariant() switch
        {
            "productname" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.ProductName)
                : projected.OrderBy(r => r.ProductName),
            "batchno" or "batch" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.BatchNo)
                : projected.OrderBy(r => r.BatchNo),
            "qty" or "quantity" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.Qty)
                : projected.OrderBy(r => r.Qty),
            _ => filter.IsDescending()
                ? projected.OrderByDescending(r => r.ExpiryDate)
                : projected.OrderBy(r => r.ExpiryDate),
        };

        var totalRecords = await projected.CountAsync();
        var pageRows = await projected
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var data = pageRows.Select(b =>
        {
            var expiry = b.ExpiryDate!.Value.Date;
            var days = (expiry - today).Days;
            var status = days < 0 ? "Expired" : days <= 30 ? "Near Expiry" : "Valid";
            return new ExpiryReportRowDto
            {
                ProductBatchId = b.Id,
                ProductId = b.ProductId,
                ProductName = b.ProductName,
                ProductCode = b.ProductCode,
                BatchNo = b.BatchNo,
                ExpiryDate = b.ExpiryDate,
                DaysToExpiry = days,
                Status = status,
                Qty = b.Qty,
                WarehouseId = b.WarehouseId,
                WarehouseName = b.WarehouseName,
                SaleRate = b.SaleRate,
                PurchaseRate = b.PurchaseRate,
                CostValue = Math.Round(b.Qty * b.PurchaseRate, 2),
            };
        }).ToList();

        var paged = ReportPagedResultDto<ExpiryReportRowDto>.Create(data, totalRecords, pageNumber, pageSize);
        return new ExpiryReportPagedResultDto
        {
            Data = paged.Data,
            TotalRecords = paged.TotalRecords,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalPages = paged.TotalPages,
            Summary = summary,
        };
    }

    public async Task<ReportPagedResultDto<BatchStockReportRowDto>> GetBatchStockReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var query = _db.ProductBatches
            .AsNoTracking()
            .Where(b => b.BusinessId == filter.BusinessId && b.Qty != 0);

        if (filter.BranchId > 0)
            query = query.Where(b => b.BranchId == filter.BranchId);

        if (filter.ProductId is > 0)
            query = query.Where(b => b.ProductId == filter.ProductId);

        // Date filter: batches created in range, or expiring in range when expiry is set.
        query = query.Where(b =>
            (b.CreatedAt >= from && b.CreatedAt < toExclusive) ||
            (b.ExpiryDate != null && b.ExpiryDate >= from && b.ExpiryDate < toExclusive));

        var projected = query.Select(b => new BatchStockReportRowDto
        {
            ProductBatchId = b.Id,
            ProductId = b.ProductId,
            ProductName = b.Product.ProductName,
            ProductCode = b.Product.ProductCode,
            BatchNo = b.BatchNo,
            ExpiryDate = b.ExpiryDate,
            Qty = b.Qty,
            PurchaseRate = b.PurchaseRate,
            SaleRate = b.SaleRate,
            StockValue = b.Qty * b.PurchaseRate,
            WarehouseId = b.WarehouseId,
            WarehouseName = b.Warehouse.Name,
        });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            projected = projected.Where(r =>
                r.ProductName.ToLower().Contains(term) ||
                r.ProductCode.ToLower().Contains(term) ||
                r.BatchNo.ToLower().Contains(term) ||
                r.WarehouseName.ToLower().Contains(term));
        }

        projected = (filter.SortColumn ?? "productName").ToLowerInvariant() switch
        {
            "batchno" or "batch" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.BatchNo)
                : projected.OrderBy(r => r.BatchNo),
            "qty" or "quantity" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.Qty)
                : projected.OrderBy(r => r.Qty),
            "stockvalue" or "value" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.StockValue)
                : projected.OrderBy(r => r.StockValue),
            "expirydate" or "expiry" => filter.IsDescending()
                ? projected.OrderByDescending(r => r.ExpiryDate)
                : projected.OrderBy(r => r.ExpiryDate),
            _ => filter.IsDescending()
                ? projected.OrderByDescending(r => r.ProductName)
                : projected.OrderBy(r => r.ProductName),
        };

        return await PaginateAsync(projected, pageNumber, pageSize);
    }

    public async Task<ReportPagedResultDto<FastMovingMedicineReportRowDto>> GetFastMovingMedicinesReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var (from, toExclusive) = filter.ResolveDateRange();

        var itemQuery = _db.SaleInvoiceItems
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && !i.SaleInvoice.IsDeleted
                     && i.SaleInvoice.Status == SaleInvoiceStatus.Completed
                     && i.SaleInvoice.SaleDate >= from
                     && i.SaleInvoice.SaleDate < toExclusive);

        if (filter.BranchId > 0)
            itemQuery = itemQuery.Where(i => i.BranchId == filter.BranchId);

        if (filter.CategoryId is > 0)
            itemQuery = itemQuery.Where(i => i.Product.CategoryId == filter.CategoryId);

        var grouped = itemQuery
            .GroupBy(i => new
            {
                i.ProductId,
                i.Product.ProductName,
                i.Product.ProductCode,
                CategoryName = i.Product.Category.Name
            })
            .Select(g => new FastMovingMedicineReportRowDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                ProductCode = g.Key.ProductCode,
                CategoryName = g.Key.CategoryName,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalBaseQuantity = g.Sum(x => x.BaseQuantity),
                TotalAmount = g.Sum(x => x.LineTotal),
                InvoiceCount = g.Select(x => x.SaleInvoiceId).Distinct().Count(),
                Rank = 0,
            });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            grouped = grouped.Where(r =>
                r.ProductName.ToLower().Contains(term) ||
                r.ProductCode.ToLower().Contains(term) ||
                (r.CategoryName != null && r.CategoryName.ToLower().Contains(term)));
        }

        // Fast movers: highest quantity first by default.
        grouped = (filter.SortColumn ?? "totalQuantity").ToLowerInvariant() switch
        {
            "productname" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.ProductName)
                : grouped.OrderBy(r => r.ProductName),
            "totalamount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.TotalAmount)
                : grouped.OrderBy(r => r.TotalAmount),
            "invoicecount" => filter.IsDescending()
                ? grouped.OrderByDescending(r => r.InvoiceCount)
                : grouped.OrderBy(r => r.InvoiceCount),
            _ => filter.SortColumn == null || !filter.IsDescending()
                ? grouped.OrderByDescending(r => r.TotalQuantity)
                : grouped.OrderBy(r => r.TotalQuantity),
        };

        var paged = await PaginateAsync(grouped, pageNumber, pageSize);
        var rankBase = (paged.PageNumber - 1) * paged.PageSize;
        var ranked = paged.Data.Select((row, index) =>
        {
            row.Rank = rankBase + index + 1;
            return row;
        }).ToList();

        return ReportPagedResultDto<FastMovingMedicineReportRowDto>.Create(
            ranked, paged.TotalRecords, paged.PageNumber, paged.PageSize);
    }

    public async Task<AgingReportPagedResultDto<ReceivableAgingRowDto>> GetReceivableAgingReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var asOfDate = (filter.ToDate ?? BusinessTime.Today).Date;

        var invoiceQuery = _db.SaleInvoices
            .AsNoTracking()
            .Where(i => i.BusinessId == filter.BusinessId
                     && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.IsCreditSale
                     && i.CustomerId != null);

        if (filter.BranchId > 0)
            invoiceQuery = invoiceQuery.Where(i => i.BranchId == filter.BranchId);

        if (filter.CustomerId is > 0)
            invoiceQuery = invoiceQuery.Where(i => i.CustomerId == filter.CustomerId);

        if (filter.FromDate.HasValue)
            invoiceQuery = invoiceQuery.Where(i => i.SaleDate >= BusinessTime.StartUtc(filter.FromDate.Value));

        if (filter.ToDate.HasValue)
            invoiceQuery = invoiceQuery.Where(i => i.SaleDate < BusinessTime.EndUtc(filter.ToDate.Value));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            invoiceQuery = invoiceQuery.Where(i =>
                i.InvoiceNo.ToLower().Contains(term) ||
                (i.Customer != null && i.Customer.Name.ToLower().Contains(term)));
        }

        var invoiceRows = await invoiceQuery
            .Select(inv => new
            {
                inv.Id,
                inv.InvoiceNo,
                InvoiceDate = inv.SaleDate,
                CustomerId = inv.CustomerId!.Value,
                CustomerName = inv.Customer != null ? inv.Customer.Name : "Unknown",
                DocumentTotal = inv.GrandTotal,
                inv.BranchId,
                CustomerAccountId = inv.Customer != null ? inv.Customer.AccountId : null,
            })
            .ToListAsync();

        var accountIds = invoiceRows
            .Where(r => r.CustomerAccountId.HasValue)
            .Select(r => r.CustomerAccountId!.Value)
            .Distinct()
            .ToList();
        var branchFilter = filter.BranchId > 0 ? filter.BranchId : (int?)null;
        var glCharges = await _glReporting.GetPartyDocumentChargesAsync(
            accountIds, GlTransactionType.Sale, branchFilter, asOfDate);

        var paidTotals = new Dictionary<int, decimal>();
        foreach (var branchGroup in invoiceRows.GroupBy(x => x.BranchId))
        {
            var branchPaid = await _invoicePayments.GetPaidTotalsForSaleInvoicesAsOfAsync(
                branchGroup.Select(x => x.Id), filter.BusinessId, branchGroup.Key, asOfDate);
            foreach (var item in branchPaid)
                paidTotals[item.Key] = item.Value;
        }

        var allRows = invoiceRows
            .Select(r =>
            {
                var total = glCharges.GetValueOrDefault(r.Id);
                if (total <= 0)
                    total = r.DocumentTotal;
                return BuildReceivableAgingRow(
                    r.Id,
                    r.CustomerId,
                    r.CustomerName,
                    r.InvoiceNo,
                    r.InvoiceDate,
                    total,
                    paidTotals.GetValueOrDefault(r.Id),
                    asOfDate);
            })
            .Where(r => r.Outstanding > 0)
            .ToList();

        var summary = BuildAgingSummary(allRows.Select(r => (r.Outstanding, r.AgingBucket)), asOfDate);

        var filtered = allRows
            .Where(r => MatchesAgingBucketFilter(r.DaysOverdue, filter.AgingBucket))
            .AsQueryable();

        filtered = ApplyReceivableAgingSort(filtered, filter.SortColumn, filter.IsDescending());
        var paged = PaginateList(filtered.ToList(), pageNumber, pageSize);

        return new AgingReportPagedResultDto<ReceivableAgingRowDto>
        {
            Data = paged.Data,
            TotalRecords = paged.TotalRecords,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalPages = paged.TotalPages,
            Summary = summary
        };
    }

    public async Task<AgingReportPagedResultDto<PayableAgingRowDto>> GetPayableAgingReportAsync(ReportFilterDto filter)
    {
        var (pageNumber, pageSize) = filter.Normalize();
        var asOfDate = (filter.ToDate ?? BusinessTime.Today).Date;

        var purchaseQuery = _db.Purchases
            .AsNoTracking()
            .Where(p => p.BusinessId == filter.BusinessId
                     && !p.IsDeleted
                     && p.Status == PurchaseStatus.Posted
                     && p.IsCreditPurchase);

        if (filter.BranchId > 0)
            purchaseQuery = purchaseQuery.Where(p => p.BranchId == filter.BranchId);

        if (filter.SupplierId is > 0)
            purchaseQuery = purchaseQuery.Where(p => p.SupplierId == filter.SupplierId);

        if (filter.FromDate.HasValue)
            purchaseQuery = purchaseQuery.Where(p => p.PurchaseDate >= BusinessTime.StartUtc(filter.FromDate.Value));

        if (filter.ToDate.HasValue)
            purchaseQuery = purchaseQuery.Where(p => p.PurchaseDate < BusinessTime.EndUtc(filter.ToDate.Value));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            purchaseQuery = purchaseQuery.Where(p =>
                p.InvoiceNo.ToLower().Contains(term) ||
                p.Supplier.Name.ToLower().Contains(term));
        }

        var purchaseRows = await purchaseQuery
            .Select(pur => new
            {
                pur.Id,
                pur.InvoiceNo,
                InvoiceDate = pur.PurchaseDate,
                pur.SupplierId,
                SupplierName = pur.Supplier.Name,
                DocumentTotal = pur.TotalAmount,
                pur.BranchId,
                SupplierAccountId = pur.Supplier.AccountId,
            })
            .ToListAsync();

        var accountIds = purchaseRows
            .Where(r => r.SupplierAccountId.HasValue)
            .Select(r => r.SupplierAccountId!.Value)
            .Distinct()
            .ToList();
        var branchFilter = filter.BranchId > 0 ? filter.BranchId : (int?)null;
        var glCharges = await _glReporting.GetPartyDocumentChargesAsync(
            accountIds, GlTransactionType.Purchase, branchFilter, asOfDate);

        var paidTotals = new Dictionary<int, decimal>();
        foreach (var branchGroup in purchaseRows.GroupBy(p => p.BranchId))
        {
            var branchPaid = await _invoicePayments.GetPaidTotalsForPurchasesAsOfAsync(
                branchGroup.Select(p => p.Id), filter.BusinessId, branchGroup.Key, asOfDate);
            foreach (var item in branchPaid)
                paidTotals[item.Key] = item.Value;
        }

        var allRows = purchaseRows
            .Select(r =>
            {
                var total = glCharges.GetValueOrDefault(r.Id);
                if (total <= 0)
                    total = r.DocumentTotal;
                return BuildPayableAgingRow(
                    r.Id,
                    r.SupplierId,
                    r.SupplierName,
                    r.InvoiceNo,
                    r.InvoiceDate,
                    total,
                    paidTotals.GetValueOrDefault(r.Id),
                    asOfDate);
            })
            .Where(r => r.Outstanding > 0)
            .ToList();

        var summary = BuildAgingSummary(allRows.Select(r => (r.Outstanding, r.AgingBucket)), asOfDate);

        var filtered = allRows
            .Where(r => MatchesAgingBucketFilter(r.DaysOverdue, filter.AgingBucket))
            .AsQueryable();

        filtered = ApplyPayableAgingSort(filtered, filter.SortColumn, filter.IsDescending());
        var paged = PaginateList(filtered.ToList(), pageNumber, pageSize);

        return new AgingReportPagedResultDto<PayableAgingRowDto>
        {
            Data = paged.Data,
            TotalRecords = paged.TotalRecords,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalPages = paged.TotalPages,
            Summary = summary
        };
    }

    private static ReceivableAgingRowDto BuildReceivableAgingRow(
        int invoiceId, int customerId, string customerName, string invoiceNo,
        DateTime invoiceDate, decimal totalAmount, decimal paidAmount, DateTime asOfDate)
    {
        var outstanding = totalAmount - paidAmount;
        var daysOverdue = CalculateDaysOverdue(invoiceDate, asOfDate);
        return new ReceivableAgingRowDto
        {
            InvoiceId = invoiceId,
            CustomerId = customerId,
            CustomerName = customerName,
            InvoiceNo = invoiceNo,
            InvoiceDate = invoiceDate,
            TotalAmount = totalAmount,
            PaidAmount = paidAmount,
            Outstanding = outstanding,
            DaysOverdue = daysOverdue,
            AgingBucket = ResolveAgingBucket(daysOverdue)
        };
    }

    private static PayableAgingRowDto BuildPayableAgingRow(
        int invoiceId, int supplierId, string supplierName, string invoiceNo,
        DateTime invoiceDate, decimal totalAmount, decimal paidAmount, DateTime asOfDate)
    {
        var outstanding = totalAmount - paidAmount;
        var daysOverdue = CalculateDaysOverdue(invoiceDate, asOfDate);
        return new PayableAgingRowDto
        {
            InvoiceId = invoiceId,
            SupplierId = supplierId,
            SupplierName = supplierName,
            InvoiceNo = invoiceNo,
            InvoiceDate = invoiceDate,
            TotalAmount = totalAmount,
            PaidAmount = paidAmount,
            Outstanding = outstanding,
            DaysOverdue = daysOverdue,
            AgingBucket = ResolveAgingBucket(daysOverdue)
        };
    }

    private static int CalculateDaysOverdue(DateTime invoiceDate, DateTime asOfDate)
    {
        var days = (asOfDate - BusinessTime.DayOf(invoiceDate)).Days;
        return Math.Max(0, days);
    }

    private static string ResolveAgingBucket(int daysOverdue) => daysOverdue switch
    {
        <= 30 => "0-30",
        <= 60 => "31-60",
        <= 90 => "61-90",
        _ => "90+"
    };

    private static bool MatchesAgingBucketFilter(int daysOverdue, string? bucketFilter)
    {
        if (string.IsNullOrWhiteSpace(bucketFilter))
            return true;

        var normalized = bucketFilter.Trim().ToLowerInvariant();
        var bucket = ResolveAgingBucket(daysOverdue);
        return normalized switch
        {
            "0-30" or "0to30" or "030" => bucket == "0-30",
            "31-60" or "31to60" or "3160" => bucket == "31-60",
            "61-90" or "61to90" or "6190" => bucket == "61-90",
            "90+" or "90plus" or "90 plus" => bucket == "90+",
            _ => bucket.Equals(bucketFilter, StringComparison.OrdinalIgnoreCase)
        };
    }

    private static AgingReportSummaryDto BuildAgingSummary(
        IEnumerable<(decimal Outstanding, string Bucket)> rows, DateTime asOfDate)
    {
        var list = rows.ToList();
        return new AgingReportSummaryDto
        {
            AsOfDate = asOfDate,
            TotalOutstanding = list.Sum(r => r.Outstanding),
            Bucket0To30 = list.Where(r => r.Bucket == "0-30").Sum(r => r.Outstanding),
            Bucket31To60 = list.Where(r => r.Bucket == "31-60").Sum(r => r.Outstanding),
            Bucket61To90 = list.Where(r => r.Bucket == "61-90").Sum(r => r.Outstanding),
            Bucket90Plus = list.Where(r => r.Bucket == "90+").Sum(r => r.Outstanding)
        };
    }

    private static IQueryable<ReceivableAgingRowDto> ApplyReceivableAgingSort(
        IQueryable<ReceivableAgingRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "daysOverdue").ToLowerInvariant() switch
        {
            "customername" or "customer" => descending
                ? query.OrderByDescending(r => r.CustomerName).ThenByDescending(r => r.DaysOverdue)
                : query.OrderBy(r => r.CustomerName).ThenBy(r => r.DaysOverdue),
            "invoiceno" or "invoice" => descending
                ? query.OrderByDescending(r => r.InvoiceNo)
                : query.OrderBy(r => r.InvoiceNo),
            "invoicedate" or "date" => descending
                ? query.OrderByDescending(r => r.InvoiceDate)
                : query.OrderBy(r => r.InvoiceDate),
            "totalamount" or "total" => descending
                ? query.OrderByDescending(r => r.TotalAmount)
                : query.OrderBy(r => r.TotalAmount),
            "paidamount" or "paid" => descending
                ? query.OrderByDescending(r => r.PaidAmount)
                : query.OrderBy(r => r.PaidAmount),
            "outstanding" or "balance" => descending
                ? query.OrderByDescending(r => r.Outstanding)
                : query.OrderBy(r => r.Outstanding),
            "agingbucket" or "bucket" => descending
                ? query.OrderByDescending(r => r.DaysOverdue)
                : query.OrderBy(r => r.DaysOverdue),
            _ => descending
                ? query.OrderByDescending(r => r.DaysOverdue).ThenByDescending(r => r.InvoiceDate)
                : query.OrderBy(r => r.DaysOverdue).ThenBy(r => r.InvoiceDate)
        };
    }

    private static IQueryable<PayableAgingRowDto> ApplyPayableAgingSort(
        IQueryable<PayableAgingRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "daysOverdue").ToLowerInvariant() switch
        {
            "suppliername" or "supplier" => descending
                ? query.OrderByDescending(r => r.SupplierName).ThenByDescending(r => r.DaysOverdue)
                : query.OrderBy(r => r.SupplierName).ThenBy(r => r.DaysOverdue),
            "invoiceno" or "invoice" => descending
                ? query.OrderByDescending(r => r.InvoiceNo)
                : query.OrderBy(r => r.InvoiceNo),
            "invoicedate" or "date" => descending
                ? query.OrderByDescending(r => r.InvoiceDate)
                : query.OrderBy(r => r.InvoiceDate),
            "totalamount" or "total" => descending
                ? query.OrderByDescending(r => r.TotalAmount)
                : query.OrderBy(r => r.TotalAmount),
            "paidamount" or "paid" => descending
                ? query.OrderByDescending(r => r.PaidAmount)
                : query.OrderBy(r => r.PaidAmount),
            "outstanding" or "balance" => descending
                ? query.OrderByDescending(r => r.Outstanding)
                : query.OrderBy(r => r.Outstanding),
            "agingbucket" or "bucket" => descending
                ? query.OrderByDescending(r => r.DaysOverdue)
                : query.OrderBy(r => r.DaysOverdue),
            _ => descending
                ? query.OrderByDescending(r => r.DaysOverdue).ThenByDescending(r => r.InvoiceDate)
                : query.OrderBy(r => r.DaysOverdue).ThenBy(r => r.InvoiceDate)
        };
    }

    private static ReportPagedResultDto<T> PaginateList<T>(
        List<T> rows, int pageNumber, int pageSize)
    {
        var totalRecords = rows.Count;
        var paged = rows
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return ReportPagedResultDto<T>.Create(paged, totalRecords, pageNumber, pageSize);
    }

    private static async Task<ReportPagedResultDto<T>> PaginateAsync<T>(
        IQueryable<T> query, int pageNumber, int pageSize)
    {
        var totalRecords = await query.CountAsync();
        var data = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return ReportPagedResultDto<T>.Create(data, totalRecords, pageNumber, pageSize);
    }

    private static IQueryable<ProductWiseSalesReportRowDto> ApplyProductWiseSalesSort(
        IQueryable<ProductWiseSalesReportRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "totalAmount").ToLowerInvariant() switch
        {
            "margin" => descending
                ? query.OrderByDescending(r => r.TotalAmount == 0 ? 0 : r.GrossProfit / r.TotalAmount)
                : query.OrderBy(r => r.TotalAmount == 0 ? 0 : r.GrossProfit / r.TotalAmount),
            "productname" or "product" => descending
                ? query.OrderByDescending(r => r.ProductName)
                : query.OrderBy(r => r.ProductName),
            "productcode" or "code" => descending
                ? query.OrderByDescending(r => r.ProductCode)
                : query.OrderBy(r => r.ProductCode),
            "sku" => descending
                ? query.OrderByDescending(r => r.Sku)
                : query.OrderBy(r => r.Sku),
            "categoryname" or "category" => descending
                ? query.OrderByDescending(r => r.CategoryName)
                : query.OrderBy(r => r.CategoryName),
            "subcategoryname" or "subcategory" => descending
                ? query.OrderByDescending(r => r.SubCategoryName)
                : query.OrderBy(r => r.SubCategoryName),
            "brandname" or "brand" => descending
                ? query.OrderByDescending(r => r.BrandName)
                : query.OrderBy(r => r.BrandName),
            "totalquantity" or "quantity" or "qty" => descending
                ? query.OrderByDescending(r => r.TotalQuantity)
                : query.OrderBy(r => r.TotalQuantity),
            "totalamount" or "amount" or "sales" => descending
                ? query.OrderByDescending(r => r.TotalAmount)
                : query.OrderBy(r => r.TotalAmount),
            "totaldiscount" or "discount" => descending
                ? query.OrderByDescending(r => r.TotalDiscount)
                : query.OrderBy(r => r.TotalDiscount),
            "totaltax" or "tax" => descending
                ? query.OrderByDescending(r => r.TotalTax)
                : query.OrderBy(r => r.TotalTax),
            "totalcost" or "cost" => descending
                ? query.OrderByDescending(r => r.TotalCost)
                : query.OrderBy(r => r.TotalCost),
            "grossprofit" or "profit" => descending
                ? query.OrderByDescending(r => r.GrossProfit)
                : query.OrderBy(r => r.GrossProfit),
            "invoicecount" or "invoices" => descending
                ? query.OrderByDescending(r => r.InvoiceCount)
                : query.OrderBy(r => r.InvoiceCount),
            _ => descending
                ? query.OrderByDescending(r => r.TotalAmount).ThenByDescending(r => r.ProductName)
                : query.OrderBy(r => r.TotalAmount).ThenBy(r => r.ProductName),
        };
    }

    private static IQueryable<SalesReportRowDto> ApplySalesSort(
        IQueryable<SalesReportRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "saleDate").ToLowerInvariant() switch
        {
            "invoiceno" or "invoice" => descending
                ? query.OrderByDescending(r => r.InvoiceNo)
                : query.OrderBy(r => r.InvoiceNo),
            "customername" or "customer" => descending
                ? query.OrderByDescending(r => r.CustomerName)
                : query.OrderBy(r => r.CustomerName),
            "grandtotal" or "total" => descending
                ? query.OrderByDescending(r => r.GrandTotal)
                : query.OrderBy(r => r.GrandTotal),
            "paidamount" or "paid" => descending
                ? query.OrderByDescending(r => r.PaidAmount)
                : query.OrderBy(r => r.PaidAmount),
            "balancedue" or "balance" => descending
                ? query.OrderByDescending(r => r.BalanceDue)
                : query.OrderBy(r => r.BalanceDue),
            "paymentmethod" => descending
                ? query.OrderByDescending(r => r.PaymentMethod)
                : query.OrderBy(r => r.PaymentMethod),
            _ => descending
                ? query.OrderByDescending(r => r.SaleDate).ThenByDescending(r => r.Id)
                : query.OrderBy(r => r.SaleDate).ThenBy(r => r.Id)
        };
    }

    private static IQueryable<PurchaseReportRowDto> ApplyPurchaseSort(
        IQueryable<PurchaseReportRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "purchaseDate").ToLowerInvariant() switch
        {
            "invoiceno" or "invoice" => descending
                ? query.OrderByDescending(r => r.InvoiceNo)
                : query.OrderBy(r => r.InvoiceNo),
            "suppliername" or "supplier" => descending
                ? query.OrderByDescending(r => r.SupplierName)
                : query.OrderBy(r => r.SupplierName),
            "totalamount" or "total" => descending
                ? query.OrderByDescending(r => r.TotalAmount)
                : query.OrderBy(r => r.TotalAmount),
            "paidamount" or "paid" => descending
                ? query.OrderByDescending(r => r.PaidAmount)
                : query.OrderBy(r => r.PaidAmount),
            "balancedue" or "balance" => descending
                ? query.OrderByDescending(r => r.BalanceDue)
                : query.OrderBy(r => r.BalanceDue),
            _ => descending
                ? query.OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.Id)
                : query.OrderBy(r => r.PurchaseDate).ThenBy(r => r.Id)
        };
    }

    private static IQueryable<CustomerOutstandingRowDto> ApplyCustomerOutstandingSort(
        IQueryable<CustomerOutstandingRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "outstandingAmount").ToLowerInvariant() switch
        {
            "customercode" or "code" => descending
                ? query.OrderByDescending(r => r.CustomerCode)
                : query.OrderBy(r => r.CustomerCode),
            "customername" or "customer" or "name" => descending
                ? query.OrderByDescending(r => r.CustomerName)
                : query.OrderBy(r => r.CustomerName),
            "openingbalance" => descending
                ? query.OrderByDescending(r => r.OpeningBalance)
                : query.OrderBy(r => r.OpeningBalance),
            "invoiceoutstanding" => descending
                ? query.OrderByDescending(r => r.InvoiceOutstanding)
                : query.OrderBy(r => r.InvoiceOutstanding),
            "outstandinginvoices" or "invoices" => descending
                ? query.OrderByDescending(r => r.OutstandingInvoices)
                : query.OrderBy(r => r.OutstandingInvoices),
            "lastsaledate" => descending
                ? query.OrderByDescending(r => r.LastSaleDate)
                : query.OrderBy(r => r.LastSaleDate),
            _ => descending
                ? query.OrderByDescending(r => r.OutstandingAmount).ThenByDescending(r => r.CustomerName)
                : query.OrderBy(r => r.OutstandingAmount).ThenBy(r => r.CustomerName)
        };
    }

    private static IQueryable<SupplierPayableRowDto> ApplySupplierPayableSort(
        IQueryable<SupplierPayableRowDto> query, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "payableAmount").ToLowerInvariant() switch
        {
            "suppliercode" or "code" => descending
                ? query.OrderByDescending(r => r.SupplierCode)
                : query.OrderBy(r => r.SupplierCode),
            "suppliername" or "supplier" or "name" => descending
                ? query.OrderByDescending(r => r.SupplierName)
                : query.OrderBy(r => r.SupplierName),
            "invoicepayable" => descending
                ? query.OrderByDescending(r => r.InvoicePayable)
                : query.OrderBy(r => r.InvoicePayable),
            "outstandinginvoices" or "invoices" => descending
                ? query.OrderByDescending(r => r.OutstandingInvoices)
                : query.OrderBy(r => r.OutstandingInvoices),
            "lastpurchasedate" => descending
                ? query.OrderByDescending(r => r.LastPurchaseDate)
                : query.OrderBy(r => r.LastPurchaseDate),
            _ => descending
                ? query.OrderByDescending(r => r.PayableAmount).ThenByDescending(r => r.SupplierName)
                : query.OrderBy(r => r.PayableAmount).ThenBy(r => r.SupplierName)
        };
    }

    private static List<ProfitLossRowDto> ApplyProfitLossSort(
        List<ProfitLossRowDto> rows, string? sortColumn, bool descending)
    {
        return (sortColumn ?? "date").ToLowerInvariant() switch
        {
            "revenue" => descending
                ? rows.OrderByDescending(r => r.Revenue).ToList()
                : rows.OrderBy(r => r.Revenue).ToList(),
            "costofgoodssold" or "cogs" => descending
                ? rows.OrderByDescending(r => r.CostOfGoodsSold).ToList()
                : rows.OrderBy(r => r.CostOfGoodsSold).ToList(),
            "grossprofit" => descending
                ? rows.OrderByDescending(r => r.GrossProfit).ToList()
                : rows.OrderBy(r => r.GrossProfit).ToList(),
            "expenses" => descending
                ? rows.OrderByDescending(r => r.Expenses).ToList()
                : rows.OrderBy(r => r.Expenses).ToList(),
            "netprofit" or "profit" => descending
                ? rows.OrderByDescending(r => r.NetProfit).ToList()
                : rows.OrderBy(r => r.NetProfit).ToList(),
            "salescount" => descending
                ? rows.OrderByDescending(r => r.SalesCount).ToList()
                : rows.OrderBy(r => r.SalesCount).ToList(),
            _ => descending
                ? rows.OrderByDescending(r => r.Date).ToList()
                : rows.OrderBy(r => r.Date).ToList()
        };
    }

    private sealed class PartyInvoiceBalanceAgg
    {
        public int PartyId { get; init; }
        public decimal InvoiceBalance { get; init; }
        public int OutstandingInvoices { get; init; }
        public DateTime LastDate { get; init; }
    }
}
