using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Dashboard.DTOs;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private const int TrendDays = 30;
    private const int RecentLimit = 10;

    private readonly POSDbContext _db;
    private readonly IPermissionService _permissionService;
    private readonly IGlReportingRepository _glReporting;
    private readonly IModuleSettingService _moduleSettings;

    public DashboardController(
        POSDbContext db,
        IPermissionService permissionService,
        IGlReportingRepository glReporting,
        IModuleSettingService moduleSettings)
    {
        _moduleSettings = moduleSettings;
        _db = db;
        _permissionService = permissionService;
        _glReporting = glReporting;
    }

    /// <summary>Personal sales summary for the logged-in user only (cashier / sales person).</summary>
    [HttpGet("my-sales-summary")]
    public async Task<IActionResult> GetMySalesSummary([FromQuery] int? branchId, [FromQuery] int? businessId)
    {
        var roleName = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var roleId   = int.TryParse(User.FindFirstValue("roleId"), out var rid) ? rid : 0;

        if (!RoleNames.CanBypassPermissions(roleName))
        {
            var hasPos = await _permissionService.HasPermissionAsync(roleId, roleName, PermissionModules.PosBilling, PermissionActions.View);
            var hasSales = await _permissionService.HasPermissionAsync(roleId, roleName, PermissionModules.Sales, PermissionActions.View);
            var hasOrders = await _permissionService.HasPermissionAsync(roleId, roleName, PermissionModules.Orders, PermissionActions.View);
            if (!hasPos && !hasSales && !hasOrders)
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "You do not have permission to view sales summary." });
        }

        var userId = ResolveCurrentUserId();
        if (userId <= 0)
            return Unauthorized(new { message = "User identity is missing from the token." });

        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => new { u.Id, u.FullName, u.Username })
            .FirstOrDefaultAsync();

        if (user == null)
            return NotFound(new { message = "User not found." });

        var biz    = this.ResolveBusinessId(businessId);
        var branch = this.ResolveBranchId(branchId);

        if (branch <= 0 && !RoleNames.HasGlobalBranchAccess(roleName))
        {
            branch = int.TryParse(User.FindFirstValue("branchId"), out var claimBranch) && claimBranch > 0
                ? claimBranch
                : this.ResolveBranchId(null);
        }

        if (branch <= 0)
            return BadRequest(new { message = "Please select a branch to view your sales summary." });

        var branchName = await _db.Branches.AsNoTracking()
            .Where(b => b.Id == branch)
            .Select(b => b.Name)
            .FirstOrDefaultAsync() ?? "Unknown";

        var now        = DateTime.UtcNow;
        var todayStart = now.Date;
        var todayEnd   = todayStart.AddDays(1);
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var trendStart = todayStart.AddDays(-TrendDays);

        var mySalesQuery = ApplyUserSalesFilter(
            _db.SaleInvoices.AsNoTracking()
                .Where(i => i.BusinessId == biz
                         && i.BranchId == branch
                         && i.Status == SaleInvoiceStatus.Completed),
            userId,
            user.FullName,
            user.Username);

        var todayQuery  = mySalesQuery.Where(i => i.SaleDate >= todayStart && i.SaleDate < todayEnd);
        var monthQuery  = mySalesQuery.Where(i => i.SaleDate >= monthStart && i.SaleDate < todayEnd);
        var trendQuery  = mySalesQuery.Where(i => i.SaleDate >= trendStart && i.SaleDate < todayEnd);

        var todayAgg = await todayQuery
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total     = g.Sum(x => x.GrandTotal),
                Count     = g.Count(),
                Cash      = g.Sum(x => x.CashAmount),
                Card      = g.Sum(x => x.CardAmount),
            })
            .FirstOrDefaultAsync();

        var monthInvoices = await monthQuery
            .Select(i => new
            {
                i.GrandTotal,
                i.PaidAmount,
                i.PaymentMethod,
                i.CashAmount,
                i.CardAmount,
            })
            .ToListAsync();

        var monthlySales    = monthInvoices.Sum(i => i.GrandTotal);
        var monthlyCount    = monthInvoices.Count;
        var pendingCount    = monthInvoices.Count(i => i.PaidAmount < i.GrandTotal);
        var paidCount       = monthInvoices.Count(i => i.PaidAmount >= i.GrandTotal);
        var averageSale     = monthlyCount > 0 ? monthlySales / monthlyCount : 0m;

        var payment = new SalesPersonPaymentDto
        {
            TotalCash   = monthInvoices.Where(i => i.PaymentMethod == SalePaymentMethod.Cash).Sum(i => i.GrandTotal),
            TotalCard   = monthInvoices.Where(i => i.PaymentMethod == SalePaymentMethod.Card).Sum(i => i.GrandTotal),
            TotalMixed  = monthInvoices.Where(i => i.PaymentMethod == SalePaymentMethod.Mixed).Sum(i => i.GrandTotal),
            CashInvoices  = monthInvoices.Count(i => i.PaymentMethod == SalePaymentMethod.Cash),
            CardInvoices  = monthInvoices.Count(i => i.PaymentMethod == SalePaymentMethod.Card),
            MixedInvoices = monthInvoices.Count(i => i.PaymentMethod == SalePaymentMethod.Mixed),
        };

        var recentSales = await mySalesQuery
            .OrderByDescending(i => i.SaleDate)
            .Take(RecentLimit)
            .Select(i => new RecentSaleDto
            {
                Id            = i.Id,
                InvoiceNo     = i.InvoiceNo,
                BranchName    = branchName,
                CashierName   = i.CashierName ?? user.FullName,
                GrandTotal    = i.GrandTotal,
                PaidAmount    = i.PaidAmount,
                PaymentStatus = i.PaidAmount >= i.GrandTotal ? "Paid" : "Pending",
                Status        = i.Status.ToString(),
                SaleDate      = i.SaleDate,
            })
            .ToListAsync();

        var trendInvoices = await trendQuery
            .Select(i => new { i.SaleDate, i.GrandTotal })
            .ToListAsync();

        var salesTrend = trendInvoices
            .GroupBy(i => i.SaleDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new SalesTrendPointDto
            {
                Date         = g.Key,
                TotalSales   = g.Sum(x => x.GrandTotal),
                InvoiceCount = g.Count(),
            })
            .ToList();

        var myItemQuery = ApplyUserSalesFilter(
            _db.SaleInvoiceItems.AsNoTracking()
                .Where(i => i.BusinessId == biz
                         && i.BranchId == branch
                         && i.SaleInvoice.Status == SaleInvoiceStatus.Completed
                         && i.SaleInvoice.SaleDate >= monthStart
                         && i.SaleInvoice.SaleDate < todayEnd),
            userId,
            user.FullName,
            user.Username);

        var topProducts = await myItemQuery
            .GroupBy(i => new { i.ProductId, i.Product.ProductName, i.Product.ProductCode })
            .Select(g => new TopProductDto
            {
                ProductId     = g.Key.ProductId,
                ProductName   = g.Key.ProductName,
                ProductCode   = g.Key.ProductCode,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalAmount   = g.Sum(x => x.LineTotal),
            })
            .OrderByDescending(p => p.TotalAmount)
            .Take(10)
            .ToListAsync();

        return Ok(new SalesPersonSummaryDto
        {
            UserId      = user.Id,
            FullName    = user.FullName,
            Username    = user.Username,
            BranchId    = branch,
            BranchName  = branchName,
            GeneratedAt = now,
            Kpis = new SalesPersonKpiDto
            {
                TodaySales          = todayAgg?.Total ?? 0m,
                TodayInvoices       = todayAgg?.Count ?? 0,
                MonthlySales        = monthlySales,
                MonthlyInvoices     = monthlyCount,
                AverageSale         = averageSale,
                TodayCash           = todayAgg?.Cash ?? 0m,
                TodayCard           = todayAgg?.Card ?? 0m,
                PendingPaymentCount = pendingCount,
                PaidCount           = paidCount,
            },
            Payment     = payment,
            RecentSales = recentSales,
            SalesTrend  = salesTrend,
            TopProducts = topProducts,
        });
    }

    private int ResolveCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                 ?? User.FindFirstValue("userId")
                 ?? User.FindFirstValue("UserId")
                 ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(claim, out var userId) && userId > 0 ? userId : 0;
    }

    private static IQueryable<SaleInvoice> ApplyUserSalesFilter(
        IQueryable<SaleInvoice> query,
        int userId,
        string fullName,
        string username)
    {
        return query.Where(i =>
            i.CreatedBy == userId
            || (i.CashierName != null && (i.CashierName == fullName || i.CashierName == username)));
    }

    private static IQueryable<SaleInvoiceItem> ApplyUserSalesFilter(
        IQueryable<SaleInvoiceItem> query,
        int userId,
        string fullName,
        string username)
    {
        return query.Where(i =>
            i.SaleInvoice.CreatedBy == userId
            || (i.SaleInvoice.CashierName != null
                && (i.SaleInvoice.CashierName == fullName || i.SaleInvoice.CashierName == username)));
    }

    /// <summary>Central control panel — aggregated KPIs, analytics, stock, financials, and charts.</summary>
    [HttpGet("overview")]
    [RequirePermission(PermissionModules.Dashboard, PermissionActions.View)]
    public async Task<IActionResult> GetOverview(
        [FromQuery] int? branchId,
        [FromQuery] int? businessId,
        [FromQuery] string? period = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int topN = 10,
        [FromQuery] int topCategories = 10)
    {
        topN = Math.Clamp(topN, 1, 100);
        topCategories = Math.Clamp(topCategories, 1, 100);
        var biz    = this.ResolveBusinessId(businessId);
        var branch = this.ResolveBranchId(branchId);

        var now        = DateTime.UtcNow;
        var todayStart = now.Date;
        var todayEnd   = todayStart.AddDays(1);
        var thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var cashFlowStart = todayStart.AddDays(-TrendDays);

        // Reporting period for sales / profit / expenses (default: this month).
        var periodKey = (period ?? "month").Trim().ToLowerInvariant();
        DateTime monthStart;
        DateTime periodEndExcl;
        string periodLabel;
        switch (periodKey)
        {
            case "today":
                monthStart = todayStart; periodEndExcl = todayEnd; periodLabel = "Today"; break;
            case "week":
                var daysSinceMonday = ((int)todayStart.DayOfWeek + 6) % 7;
                monthStart = todayStart.AddDays(-daysSinceMonday); periodEndExcl = todayEnd; periodLabel = "This week"; break;
            case "last_month":
                monthStart = thisMonthStart.AddMonths(-1); periodEndExcl = thisMonthStart; periodLabel = "Last month"; break;
            case "custom" when from.HasValue && to.HasValue && from.Value.Date <= to.Value.Date:
                monthStart = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc);
                periodEndExcl = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc);
                periodLabel = $"{from.Value:d MMM} – {to.Value:d MMM yyyy}"; break;
            default:
                periodKey = "month";
                monthStart = thisMonthStart; periodEndExcl = todayEnd; periodLabel = "This month"; break;
        }

        // Sales / profit trend charts follow the selected period. A single day is too little to
        // chart, so "Today" falls back to the last 7 days.
        var trendStart = periodKey == "today" ? todayStart.AddDays(-6) : monthStart;
        var trendEndExcl = periodEndExcl;

        var branchName = branch > 0
            ? await _db.Branches.AsNoTracking()
                .Where(b => b.Id == branch)
                .Select(b => b.Name)
                .FirstOrDefaultAsync() ?? "Unknown"
            : "All Branches";

        // ─── Base queries ───────────────────────────────────────────────────────

        var salesQuery = _db.SaleInvoices.AsNoTracking()
            .Where(i => i.BusinessId == biz && i.Status == SaleInvoiceStatus.Completed);

        if (branch > 0)
            salesQuery = salesQuery.Where(i => i.BranchId == branch);

        var monthSalesQuery = salesQuery.Where(i => i.SaleDate >= monthStart && i.SaleDate < periodEndExcl);
        var todaySalesQuery = salesQuery.Where(i => i.SaleDate >= todayStart && i.SaleDate < todayEnd);
        var trendSalesQuery = salesQuery.Where(i => i.SaleDate >= trendStart && i.SaleDate < trendEndExcl);

        var purchaseQuery = _db.Purchases.AsNoTracking()
            .Where(p => p.BusinessId == biz && p.Status == PurchaseStatus.Posted);

        if (branch > 0)
            purchaseQuery = purchaseQuery.Where(p => p.BranchId == branch);

        // ─── KPI counts ─────────────────────────────────────────────────────────

        var branchCountQuery = _db.Branches.AsNoTracking()
            .Where(b => b.BusinessId == biz && !b.IsDeleted);
        if (branch > 0)
            branchCountQuery = branchCountQuery.Where(b => b.Id == branch);

        var userCountQuery = _db.Users.AsNoTracking()
            .Where(u => u.BusinessId == biz && !u.IsDeleted && u.DeletedAt == null);
        if (branch > 0)
        {
            userCountQuery = userCountQuery.Where(u =>
                u.UserBranches.Any(ub => ub.BranchId == branch));
        }

        var totalBranches = await branchCountQuery.CountAsync();
        var totalUsers    = await userCountQuery.CountAsync();

        var todaySalesAgg = await todaySalesQuery
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Sum(x => x.GrandTotal), Count = g.Count() })
            .FirstOrDefaultAsync();

        var monthSalesAgg = await monthSalesQuery
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Sum(x => x.GrandTotal), Count = g.Count() })
            .FirstOrDefaultAsync();

        // ─── Profit (monthly) from GL transactions ───────────────────────────────

        var glBranch = branch > 0 ? branch : (int?)null;
        var periodEnd = periodEndExcl.AddDays(-1);

        var glMonthlySales = await _glReporting.GetSubtreePeriodNetAsync(
            glBranch, GlAccountDefaults.Sales, creditNormal: true, monthStart, periodEnd);
        var glMonthlyCogs = await _glReporting.GetSubtreePeriodNetAsync(
            glBranch, GlAccountDefaults.CostOfGoodsSold, creditNormal: false, monthStart, periodEnd);
        var glMonthlyPurchases = await _glReporting.GetTransactionTypeDebitTotalAsync(
            glBranch, GlTransactionType.Purchase, monthStart, periodEnd);
        var glMonthlyExpenseTotal = await _glReporting.GetAccountTypeNetAsync(
            glBranch, AccountType.Expense, monthStart, periodEnd);
        var glOperatingExpenses = Math.Max(0m, glMonthlyExpenseTotal - glMonthlyCogs);
        var glGrossProfit = glMonthlySales - glMonthlyCogs;
        var glNetProfit = glGrossProfit - glOperatingExpenses;

        var glTodaySales = await _glReporting.GetSubtreePeriodNetAsync(
            glBranch, GlAccountDefaults.Sales, creditNormal: true, todayStart, todayStart);

        // ─── Invoice line items (top products / categories only) ───────────────────

        var monthItemQuery = _db.SaleInvoiceItems.AsNoTracking()
            .Include(i => i.Product)
            .Include(i => i.Variant)
            .Include(i => i.SaleInvoice)
            .Where(i => i.BusinessId == biz
                     && i.SaleInvoice.Status == SaleInvoiceStatus.Completed
                     && i.SaleInvoice.SaleDate >= monthStart
                     && i.SaleInvoice.SaleDate < periodEndExcl);

        if (branch > 0)
            monthItemQuery = monthItemQuery.Where(i => i.BranchId == branch);

        // ─── Stock ────────────────────────────────────────────────────────────────

        var stockData = await BuildStockDataAsync(biz, branch);

        // Stock value comes from the GL Inventory account (source of truth). The ledger-based
        // per-warehouse figures stay as an approximation and can differ by sale-price vs cost.
        stockData.TotalStockValue = await _glReporting.GetSubtreeBalanceAsync(
            glBranch, GlAccountDefaults.Inventory, creditNormal: false);

        // ─── Branch analytics (monthly, from GL) ──────────────────────────────────

        var branchInvoiceCounts = await monthSalesQuery
            .GroupBy(i => i.BranchId)
            .Select(g => new
            {
                BranchId     = g.Key,
                InvoiceCount = g.Count(),
            })
            .ToListAsync();

        var salesByBranch = await _glReporting.GetSubtreePeriodNetByBranchAsync(
            GlAccountDefaults.Sales, creditNormal: true, monthStart, periodEnd);
        var cogsByBranch = await _glReporting.GetSubtreePeriodNetByBranchAsync(
            GlAccountDefaults.CostOfGoodsSold, creditNormal: false, monthStart, periodEnd);
        var expenseByBranch = await _glReporting.GetAccountTypeNetByBranchAsync(
            AccountType.Expense, monthStart, periodEnd);

        var businessBranchIds = await _db.Branches.AsNoTracking()
            .Where(b => b.BusinessId == biz && !b.IsDeleted)
            .Select(b => b.Id)
            .ToListAsync();

        if (branch > 0)
            businessBranchIds = businessBranchIds.Where(id => id == branch).ToList();

        var branchIds = salesByBranch.Keys
            .Union(cogsByBranch.Keys)
            .Union(branchInvoiceCounts.Select(b => b.BranchId))
            .Intersect(businessBranchIds)
            .ToList();

        var branchNames = await _db.Branches.AsNoTracking()
            .Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name);

        var branchAnalytics = branchIds
            .Select(bid =>
            {
                var sales = salesByBranch.GetValueOrDefault(bid);
                var cogs = cogsByBranch.GetValueOrDefault(bid);
                var expenseTotal = expenseByBranch.GetValueOrDefault(bid);
                var operating = Math.Max(0m, expenseTotal - cogs);
                var gross = sales - cogs;
                var net = gross - operating;
                var invoiceInfo = branchInvoiceCounts.FirstOrDefault(b => b.BranchId == bid);
                return new BranchAnalyticsDto
                {
                    BranchId     = bid,
                    BranchName   = branchNames.GetValueOrDefault(bid, "Unknown"),
                    TotalSales   = sales,
                    InvoiceCount = invoiceInfo?.InvoiceCount ?? 0,
                    GrossProfit  = gross,
                    NetProfit    = net,
                };
            })
            .OrderByDescending(b => b.TotalSales)
            .ToList();

        // ─── Financial summary ────────────────────────────────────────────────────

        var cashMovements = await _glReporting.GetDailyCashMovementsAsync(
            branch > 0 ? branch : null,
            cashFlowStart,
            todayEnd.AddDays(-1));

        var totalReceivables = await _glReporting.GetPartySubAccountsNetAsync(
            biz, branch > 0 ? branch : null, AccountType.Asset);
        var totalPayables = await _glReporting.GetPartySubAccountsNetAsync(
            biz, branch > 0 ? branch : null, AccountType.Liability);

        var dailyCashFlow = cashMovements
            .Select(m => new DailyCashFlowDto
            {
                Date    = m.Date,
                CashIn  = m.CashIn,
                CashOut = m.CashOut,
                NetFlow = m.CashIn - m.CashOut,
            })
            .ToList();

        // ─── User activity ────────────────────────────────────────────────────────

        var recentUsersQuery = _db.Users.AsNoTracking()
            .Include(u => u.Role)
            .Where(u => u.BusinessId == biz && !u.IsDeleted && u.DeletedAt == null);

        if (branch > 0)
            recentUsersQuery = recentUsersQuery.Where(u => u.UserBranches.Any(ub => ub.BranchId == branch));

        var recentUsers = await recentUsersQuery
            .OrderByDescending(u => u.UpdatedAt ?? u.CreatedAt)
            .Take(RecentLimit)
            .Select(u => new RecentUserDto
            {
                UserId       = u.Id,
                FullName     = u.FullName,
                Username     = u.Username,
                RoleName     = u.Role.Name,
                IsActive     = u.IsActive,
                LastActivity = u.UpdatedAt ?? u.CreatedAt,
            })
            .ToListAsync();

        var salesByUsers = await monthSalesQuery
            .Where(i => i.CashierName != null && i.CashierName != "")
            .GroupBy(i => i.CashierName!)
            .Select(g => new SalesByUserDto
            {
                CashierName  = g.Key,
                InvoiceCount = g.Count(),
                TotalSales   = g.Sum(x => x.GrandTotal),
            })
            .OrderByDescending(s => s.TotalSales)
            .Take(RecentLimit)
            .ToListAsync();

        // ─── Recent transactions ──────────────────────────────────────────────────

        var recentSales = await salesQuery
            .OrderByDescending(i => i.SaleDate)
            .Take(RecentLimit)
            .Select(i => new RecentSaleDto
            {
                Id            = i.Id,
                InvoiceNo     = i.InvoiceNo,
                BranchName    = i.Branch.Name,
                CashierName   = i.CashierName ?? "—",
                GrandTotal    = i.GrandTotal,
                PaidAmount    = i.PaidAmount,
                PaymentStatus = i.PaidAmount >= i.GrandTotal ? "Paid" : "Pending",
                Status        = i.Status.ToString(),
                SaleDate      = i.SaleDate,
            })
            .ToListAsync();

        var recentPurchases = await purchaseQuery
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .OrderByDescending(p => p.PurchaseDate)
            .Take(RecentLimit)
            .Select(p => new RecentPurchaseDto
            {
                Id           = p.Id,
                InvoiceNo    = p.InvoiceNo,
                BranchName   = p.Branch.Name,
                SupplierName = p.Supplier.Name,
                TotalAmount  = p.TotalAmount,
                Status       = p.Status.ToString(),
                PurchaseDate = p.PurchaseDate,
            })
            .ToListAsync();

        var returnQuery = _db.SaleInvoices.AsNoTracking()
            .Where(i => i.BusinessId == biz
                     && i.Status == SaleInvoiceStatus.Returned
                     && i.SaleDate >= monthStart
                     && i.SaleDate < periodEndExcl);
        if (branch > 0)
            returnQuery = returnQuery.Where(i => i.BranchId == branch);
        var returnCount = await returnQuery.CountAsync();

        var monthInvoices = await monthSalesQuery
            .Select(i => new { i.GrandTotal, i.PaidAmount })
            .ToListAsync();

        var pendingPaymentCount = monthInvoices.Count(i => i.PaidAmount < i.GrandTotal);
        var paidCount           = monthInvoices.Count(i => i.PaidAmount >= i.GrandTotal);

        // ─── Activity logs (derived from recent transactions) ─────────────────────

        var activityLogs = recentSales
            .Select(s => new ActivityLogDto
            {
                Type       = "Sale",
                Reference  = s.InvoiceNo,
                Amount     = s.GrandTotal,
                BranchName = s.BranchName,
                Timestamp  = s.SaleDate,
                Status     = s.PaymentStatus,
            })
            .Concat(recentPurchases.Select(p => new ActivityLogDto
            {
                Type       = "Purchase",
                Reference  = p.InvoiceNo,
                Amount     = p.TotalAmount,
                BranchName = p.BranchName,
                Timestamp  = p.PurchaseDate,
                Status     = p.Status,
            }))
            .OrderByDescending(a => a.Timestamp)
            .Take(RecentLimit)
            .ToList();

        // ─── Charts ───────────────────────────────────────────────────────────────

        var trendInvoices = await trendSalesQuery
            .Select(i => new { i.SaleDate, i.GrandTotal })
            .ToListAsync();

        var salesTrend = trendInvoices
            .GroupBy(i => i.SaleDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new SalesTrendPointDto
            {
                Date         = g.Key,
                TotalSales   = g.Sum(x => x.GrandTotal),
                InvoiceCount = g.Count(),
            })
            .ToList();

        var trendItems = await _db.SaleInvoiceItems.AsNoTracking()
            .Include(i => i.Product)
            .Include(i => i.Variant)
            .Include(i => i.SaleInvoice)
            .Where(i => i.BusinessId == biz
                     && i.SaleInvoice.Status == SaleInvoiceStatus.Completed
                     && i.SaleInvoice.SaleDate >= trendStart
                     && i.SaleInvoice.SaleDate < trendEndExcl)
            .Where(i => branch <= 0 || i.BranchId == branch)
            .Select(i => new
            {
                i.SaleInvoice.SaleDate,
                i.LineTotal,
                i.BaseQuantity,
                CostPrice = i.Variant != null && i.Variant.CostPriceOverride.HasValue
                    ? i.Variant.CostPriceOverride.Value
                    : i.Product.CostPrice,
            })
            .ToListAsync();

        // Cost per day comes from the GL (what was actually posted at batch/purchase cost) so the
        // chart agrees with the Gross Profit card; Product.CostPrice is only a fallback.
        var cogsAccountId = await _db.GlAccounts.AsNoTracking()
            .Where(a => !a.IsDeleted && a.IsActive && a.Name == GlAccountDefaults.CostOfGoodsSold)
            .Select(a => (int?)a.Id)
            .FirstOrDefaultAsync();
        var glCogsByDay = new Dictionary<DateTime, decimal>();
        if (cogsAccountId.HasValue)
        {
            var glCogsQuery = _db.GlTransactions.AsNoTracking()
                .Where(t => t.IsActive && t.AccountId == cogsAccountId.Value
                            && t.Date >= trendStart && t.Date < trendEndExcl);
            if (branch > 0)
                glCogsQuery = glCogsQuery.Where(t => t.BranchId == branch);
            glCogsByDay = (await glCogsQuery
                .GroupBy(t => t.Date.Date)
                .Select(g => new { Date = g.Key, Cogs = g.Sum(x => x.DebitAmount - x.CreditAmount) })
                .ToListAsync())
                .ToDictionary(x => x.Date, x => x.Cogs);
        }

        var profitTrend = trendItems
            .GroupBy(i => i.SaleDate.Date)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var revenue = g.Sum(x => x.LineTotal);
                var cost    = glCogsByDay.Count > 0
                    ? glCogsByDay.GetValueOrDefault(g.Key)
                    : g.Sum(x => x.BaseQuantity * x.CostPrice);
                return new ProfitTrendPointDto
                {
                    Date        = g.Key,
                    Revenue     = revenue,
                    Cost        = cost,
                    GrossProfit = revenue - cost,
                };
            })
            .ToList();

        var topProducts = await monthItemQuery
            .GroupBy(i => new { i.ProductId, i.Product.ProductName, i.Product.ProductCode })
            .Select(g => new TopProductDto
            {
                ProductId     = g.Key.ProductId,
                ProductName   = g.Key.ProductName,
                ProductCode   = g.Key.ProductCode,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalAmount   = g.Sum(x => x.LineTotal),
            })
            .OrderByDescending(p => p.TotalAmount)
            .Take(topN)
            .ToListAsync();

        var categoryPerformance = await monthItemQuery
            .GroupBy(i => new { i.Product.CategoryId, CategoryName = i.Product.Category.Name })
            .Select(g => new CategoryPerformanceDto
            {
                CategoryId    = g.Key.CategoryId,
                CategoryName  = g.Key.CategoryName,
                TotalSales    = g.Sum(x => x.LineTotal),
                TotalQuantity = g.Sum(x => x.Quantity),
            })
            .OrderByDescending(c => c.TotalSales)
            .Take(topCategories)
            .ToListAsync();

        // ─── Response ─────────────────────────────────────────────────────────────

        var cashDto = await BuildCashAsync(biz, branch, now);
        var expiryDto = await BuildExpiryAsync(biz, branch, todayStart);

        return Ok(new DashboardOverviewDto
        {
            Period = new DashboardPeriodDto
            {
                Key = periodKey,
                Label = periodLabel,
                From = monthStart,
                To = periodEndExcl.AddDays(-1),
            },
            Cash = cashDto,
            Expiry = expiryDto,
            BranchId   = branch,
            BranchName = branchName,
            GeneratedAt = now,
            Kpis = new DashboardKpiDto
            {
                TotalBranches    = totalBranches,
                TotalUsers       = totalUsers,
                TodaySales       = glTodaySales,
                TodayInvoices    = todaySalesAgg?.Count ?? 0,
                MonthlySales     = glMonthlySales,
                MonthlyInvoices  = monthSalesAgg?.Count ?? 0,
                GrossProfit      = glGrossProfit,
                NetProfit        = glNetProfit,
                StockValue       = stockData.TotalStockValue,
                LowStockCount    = stockData.LowStockCount,
                OutOfStockCount  = stockData.OutOfStockCount,
            },
            BranchAnalytics = branchAnalytics,
            Stock           = stockData,
            Financial = new DashboardFinancialDto
            {
                TotalSales       = glMonthlySales,
                TotalPurchases   = glMonthlyPurchases,
                GrossProfit      = glGrossProfit,
                TotalExpenses    = glOperatingExpenses,
                NetProfit        = glNetProfit,
                TotalReceivables = totalReceivables,
                TotalPayables    = totalPayables,
                DailyCashFlow    = dailyCashFlow,
            },
            UserActivity = new DashboardUserActivityDto
            {
                RecentUsers  = recentUsers,
                SalesByUsers = salesByUsers,
                ActivityLogs = activityLogs,
            },
            RecentTransactions = new DashboardRecentTransactionsDto
            {
                RecentSales          = recentSales,
                RecentPurchases      = recentPurchases,
                ReturnCount          = returnCount,
                PendingPaymentCount  = pendingPaymentCount,
                PaidCount            = paidCount,
            },
            Charts = new DashboardChartsDto
            {
                SalesTrend           = salesTrend,
                ProfitTrend          = profitTrend,
                TopProducts          = topProducts,
                CategoryPerformance  = categoryPerformance,
            },
        });
    }

    private const int LongOpenRegisterHours = 20;

    private async Task<DashboardCashDto> BuildCashAsync(int biz, int branch, DateTime now)
    {
        var sessionQuery = _db.RegisterSessions.AsNoTracking()
            .Where(s => !s.IsDeleted && s.BusinessId == biz);
        if (branch > 0)
            sessionQuery = sessionQuery.Where(s => s.BranchId == branch);

        var open = await sessionQuery
            .Where(s => !s.IsClosed)
            .Join(_db.PosRegisters.AsNoTracking(), s => s.PosRegisterId, r => r.Id,
                (s, r) => new { s.BranchId, s.OpeningBalance, s.OpenedAt, r.LinkedCashAccountId })
            .ToListAsync();

        var lastClosed = await sessionQuery
            .Where(s => s.IsClosed && s.ClosedAt != null)
            .OrderByDescending(s => s.ClosedAt)
            .Select(s => new { s.PhysicalCash, s.ExpectedClosing, s.ClosedAt })
            .FirstOrDefaultAsync();

        var dto = new DashboardCashDto
        {
            LongOpenLimitHours = LongOpenRegisterHours,
            LastClosingCash = lastClosed == null ? null : (lastClosed.PhysicalCash ?? lastClosed.ExpectedClosing),
            LastClosedAt = lastClosed?.ClosedAt,
        };

        if (open.Count == 0)
        {
            dto.Status = lastClosed != null ? "Closed" : "NotStarted";
            return dto;
        }

        decimal expected = 0, opening = 0;
        foreach (var s in open)
        {
            var gl = await _glReporting.GetGlCashAccountSessionSummaryAsync(
                s.LinkedCashAccountId, s.BranchId, s.OpenedAt, now.AddSeconds(1));
            opening += s.OpeningBalance;
            expected += s.OpeningBalance + gl.NetMovement;
        }

        var oldest = open.Min(s => s.OpenedAt);
        var hours = (now - oldest).TotalHours;
        dto.Status = "Open";
        dto.OpenRegisters = open.Count;
        dto.OpeningBalance = opening;
        dto.ExpectedCash = expected;
        dto.OpenedAt = oldest;
        dto.OpenHours = Math.Round(hours, 1);
        dto.LongOpen = hours >= LongOpenRegisterHours;
        return dto;
    }

    private async Task<DashboardExpiryDto> BuildExpiryAsync(int biz, int branch, DateTime today)
    {
        // Medical-only: skip entirely unless Medical mode and expiry tracking are on for the branch.
        int? settingBranch = branch > 0 ? branch : null;
        var medicalOn = await _moduleSettings.GetBool(
            ModuleSettingKeys.Medical, ModuleSettingKeys.MedicalSettings.IsMedicalEnabled, settingBranch);
        var expiryOn = medicalOn && await _moduleSettings.GetBool(
            ModuleSettingKeys.Medical, ModuleSettingKeys.MedicalSettings.EnableExpiryTracking, settingBranch);
        if (!expiryOn)
            return new DashboardExpiryDto { Enabled = false };

        var query = _db.ProductBatches.AsNoTracking()
            .Where(b => b.BusinessId == biz && b.Qty > 0 && b.ExpiryDate != null
                        && b.ExpiryDate <= today.AddDays(90));
        if (branch > 0)
            query = query.Where(b => b.BranchId == branch);

        var rows = await query
            .Select(b => new
            {
                b.Id,
                b.ProductId,
                ProductName = b.Product.ProductName,
                b.BatchNo,
                ExpiryDate = b.ExpiryDate!.Value,
                b.Qty,
                Value = b.Qty * b.PurchaseRate,
            })
            .OrderBy(b => b.ExpiryDate)
            .ToListAsync();

        var dto = new DashboardExpiryDto { Enabled = true };
        foreach (var r in rows)
        {
            var days = (int)(r.ExpiryDate.Date - today).TotalDays;
            if (days < 0) { dto.ExpiredCount++; dto.ExpiredValue += r.Value; }
            if (days >= 0 && days <= 30) { dto.Within30Count++; dto.Within30Value += r.Value; }
            if (days >= 0 && days <= 60) { dto.Within60Count++; dto.Within60Value += r.Value; }
            if (days >= 0 && days <= 90) { dto.Within90Count++; dto.Within90Value += r.Value; }
        }

        dto.Items = rows.Take(8).Select(r => new DashboardExpiryItemDto
        {
            BatchId = r.Id,
            ProductId = r.ProductId,
            ProductName = r.ProductName,
            BatchNo = r.BatchNo,
            ExpiryDate = r.ExpiryDate,
            Quantity = r.Qty,
            Value = r.Value,
            DaysLeft = (int)(r.ExpiryDate.Date - today).TotalDays,
        }).ToList();
        return dto;
    }

    private async Task<DashboardStockDto> BuildStockDataAsync(int businessId, int branchId)
    {
        var ledgerQuery = _db.StockLedgerEntries.AsNoTracking()
            .Where(e => e.BusinessId == businessId);

        if (branchId > 0)
            ledgerQuery = ledgerQuery.Where(e => e.BranchId == branchId);

        var balances = await ledgerQuery
            .Where(e => !e.IsDeleted)
            .GroupBy(e => new { e.ProductId, e.VariantId, e.WarehouseId, e.BranchId })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.VariantId,
                g.Key.WarehouseId,
                Quantity = g.Sum(e => e.QuantityInBaseUnit),
                StockValue = g.Sum(e => e.QuantityInBaseUnit >= 0 ? e.TotalAmount : -e.TotalAmount),
            })
            .ToListAsync();

        var productIds   = balances.Select(b => b.ProductId).Distinct().ToList();
        var variantIds   = balances.Where(b => b.VariantId.HasValue).Select(b => b.VariantId!.Value).Distinct().ToList();
        var warehouseIds = balances.Select(b => b.WarehouseId).Distinct().ToList();

        var productMap = productIds.Count > 0
            ? await _db.Products.AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => new
                {
                    p.ProductName,
                    p.ProductCode,
                    p.CostPrice,
                    p.EnableLowStockAlert,
                    p.LowStockAlertLevel
                })
            : [];

        var variantMap = variantIds.Count > 0
            ? await _db.ProductVariants.AsNoTracking()
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => new { v.VariantName, v.CostPriceOverride })
            : [];

        var warehouseMap = warehouseIds.Count > 0
            ? await _db.Warehouses.AsNoTracking()
                .Where(w => warehouseIds.Contains(w.Id))
                .ToDictionaryAsync(w => w.Id, w => w.Name)
            : [];

        var totalProducts = branchId > 0
            ? await _db.Products.AsNoTracking().CountAsync(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted)
            : await _db.Products.AsNoTracking().CountAsync(p => p.BusinessId == businessId && !p.IsDeleted);

        var totalVariants = branchId > 0
            ? await _db.ProductVariants.AsNoTracking()
                .CountAsync(v => v.BusinessId == businessId && v.BranchId == branchId && !v.IsDeleted)
            : await _db.ProductVariants.AsNoTracking()
                .CountAsync(v => v.BusinessId == businessId && !v.IsDeleted);

        var items = balances.Select(b =>
        {
            productMap.TryGetValue(b.ProductId, out var product);
            variantMap.TryGetValue(b.VariantId ?? 0, out var variant);
            warehouseMap.TryGetValue(b.WarehouseId, out var whName);

            var costPrice = variant?.CostPriceOverride ?? product?.CostPrice ?? 0m;
            var stockValue = b.Quantity > 0
                ? (b.StockValue > 0 ? b.StockValue : b.Quantity * costPrice)
                : 0m;

            return new StockAlertItemDto
            {
                ProductId     = b.ProductId,
                ProductName   = product?.ProductName ?? "Unknown",
                ProductCode   = product?.ProductCode ?? "",
                VariantId     = b.VariantId,
                VariantName   = variant?.VariantName,
                WarehouseId   = b.WarehouseId,
                WarehouseName = whName ?? "Unknown",
                Quantity      = b.Quantity,
                StockValue    = stockValue,
                AlertLevel    = product?.EnableLowStockAlert == true ? product.LowStockAlertLevel : null,
            };
        }).ToList();

        bool IsLowStock(StockAlertItemDto item)
        {
            if (item.Quantity <= 0 || !item.AlertLevel.HasValue)
                return false;
            return item.Quantity <= item.AlertLevel.Value;
        }

        var lowStockItems  = items.Where(IsLowStock).OrderBy(i => i.Quantity).Take(RecentLimit).ToList();
        var outOfStockItems = items.Where(i => i.Quantity <= 0).Take(RecentLimit).ToList();

        var warehouseDistribution = items
            .GroupBy(i => new { i.WarehouseId, i.WarehouseName })
            .Select(g => new WarehouseStockDto
            {
                WarehouseId   = g.Key.WarehouseId,
                WarehouseName = g.Key.WarehouseName,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalValue    = g.Sum(x => x.StockValue),
                ItemCount     = g.Count(),
            })
            .OrderByDescending(w => w.TotalValue)
            .ToList();

        return new DashboardStockDto
        {
            TotalProducts         = totalProducts,
            TotalVariants         = totalVariants,
            TotalQuantity         = items.Where(i => i.Quantity > 0).Sum(i => i.Quantity),
            TotalStockValue       = items.Where(i => i.Quantity > 0).Sum(i => i.StockValue),
            LowStockCount         = items.Count(IsLowStock),
            OutOfStockCount       = items.Count(i => i.Quantity <= 0),
            LowStockItems         = lowStockItems,
            OutOfStockItems       = outOfStockItems,
            WarehouseDistribution = warehouseDistribution,
        };
    }
}
