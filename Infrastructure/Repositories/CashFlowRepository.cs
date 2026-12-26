using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.CashFlow.DTOs;
using POSSystem.Application.CashFlow.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Repositories;

/// <summary>
/// Cash register operations; financial movements read from GL Transactions.
/// </summary>
public class CashFlowRepository : ICashFlowRepository
{
    private readonly POSDbContext _db;
    private readonly IGlReportingRepository _glReporting;

    public CashFlowRepository(POSDbContext db, IGlReportingRepository glReporting)
    {
        _db = db;
        _glReporting = glReporting;
    }

    public async Task<CashRegister?> GetRegisterAsync(int businessId, int branchId, DateTime date)
    {
        var dateOnly = date.Date;
        return await _db.CashRegisters
            .Include(r => r.Branch)
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.BusinessId == businessId
                && r.BranchId == branchId
                && r.RegisterDate == dateOnly);
    }

    public async Task<CashRegister> AddRegisterAsync(CashRegister register)
    {
        _db.CashRegisters.Add(register);
        await _db.SaveChangesAsync();
        return register;
    }

    public async Task UpdateRegisterAsync(CashRegister register)
    {
        _db.CashRegisters.Update(register);
        await _db.SaveChangesAsync();
    }

    public async Task<DailyCashSummaryDto> GetDailySummaryAsync(int businessId, int branchId, DateTime date)
    {
        var dateOnly = date.Date;
        var register = await GetRegisterAsync(businessId, branchId, dateOnly);
        var gl = await _glReporting.GetGlCashDaySummaryAsync(branchId, dateOnly);

        var branchName = register?.Branch?.Name
            ?? await _db.Branches.AsNoTracking().Where(b => b.Id == branchId).Select(b => b.Name).FirstOrDefaultAsync()
            ?? "Unknown";

        var opening = register?.OpeningCash ?? 0;
        var expected = opening + gl.NetMovement;
        var cashSales = gl.CashSales;
        var cardSales = gl.CardSales;
        var expenses = gl.Expenses;
        var cashIn = gl.CashIn;
        var cashOut = gl.CashOut;
        var actualClosing = register?.ActualCash;
        var difference = register?.Difference;
        var isRegistered = register != null;
        var isClosed = register?.IsClosed ?? false;

        // When the day has register sessions, report them (cash drawer only, same basis as the
        // register dashboard and close preview) instead of the whole-day GL, which also includes
        // bank movements and cash movements made outside the drawer sessions.
        var dayFromUtc = BusinessTime.StartUtc(dateOnly);
        var dayToUtc = BusinessTime.EndUtc(dateOnly);
        var sessions = await _db.RegisterSessions.AsNoTracking()
            .Where(s => !s.IsDeleted && s.BusinessId == businessId && s.BranchId == branchId)
            .Where(s => !s.IsClosed || (s.OpenedAt >= dayFromUtc && s.OpenedAt < dayToUtc) || s.SessionDate == dateOnly)
            .Join(_db.PosRegisters.AsNoTracking(), s => s.PosRegisterId, r => r.Id,
                (s, r) => new
                {
                    s.OpeningBalance, s.OpenedAt, s.ClosedAt, s.IsClosed, s.PhysicalCash, s.Difference,
                    r.LinkedCashAccountId
                })
            .OrderBy(s => s.OpenedAt)
            .ToListAsync();

        if (sessions.Count > 0)
        {
            var until = DateTime.UtcNow.AddSeconds(1);
            decimal net = 0;
            cashSales = cardSales = expenses = cashIn = cashOut = 0;
            foreach (var s in sessions)
            {
                var sg = await _glReporting.GetGlCashAccountSessionSummaryAsync(
                    s.LinkedCashAccountId, branchId, s.OpenedAt, s.IsClosed ? (s.ClosedAt ?? until) : until);
                cashSales += sg.CashSales;
                expenses += sg.Expenses;
                cashIn += sg.CashIn;
                cashOut += sg.CashOut;
                // Each session opens from the previous physical count, so the day's expected cash
                // is the last session's opening plus its own movement.
                net = s.OpeningBalance + sg.NetMovement;
            }

            opening = sessions[0].OpeningBalance;
            expected = net;
            isRegistered = true;
            isClosed = sessions.All(s => s.IsClosed);
            var last = sessions[^1];
            actualClosing = last.IsClosed ? last.PhysicalCash : null;
            difference = last.IsClosed ? last.Difference : null;
        }

        return new DailyCashSummaryDto
        {
            BranchId = branchId,
            BranchName = branchName,
            Date = dateOnly,
            OpeningCash = opening,
            TotalCashSales = cashSales,
            TotalCardSales = cardSales,
            TotalExpensesCash = expenses,
            TotalCashIn = cashIn,
            TotalCashOut = cashOut,
            TotalBankTransfers = 0,
            ExpectedClosingCash = expected,
            ActualClosingCash = actualClosing,
            Difference = difference,
            IsRegistered = isRegistered,
            IsClosed = isClosed,
        };
    }

    public async Task<MonthlyCashSummaryDto> GetMonthlySummaryAsync(int businessId, int branchId, int year, int month)
    {
        var from = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = from.AddMonths(1);

        var trendRows = await _glReporting.GetDailyCashMovementsAsync(branchId, from, to.AddDays(-1));
        var trend = trendRows.Select(r => new DailyTrendDto
        {
            Date = r.Date,
            CashIn = r.CashIn,
            CashOut = r.CashOut,
            Net = r.CashIn - r.CashOut,
        }).ToList();

        var totalIn = trend.Sum(t => t.CashIn);
        var totalOut = trend.Sum(t => t.CashOut);

        // `to` is the first day of the next month; use last day of selected month for GL period filters.
        var periodEnd = to.AddDays(-1);
        var salesNet = await _glReporting.GetAccountTypeNetAsync(branchId, AccountType.Income, from, periodEnd);
        var expenseNet = await _glReporting.GetAccountTypeNetAsync(branchId, AccountType.Expense, from, periodEnd);

        var branchName = await _db.Branches.AsNoTracking()
            .Where(b => b.Id == branchId)
            .Select(b => b.Name)
            .FirstOrDefaultAsync() ?? "Unknown";

        return new MonthlyCashSummaryDto
        {
            BranchId = branchId,
            BranchName = branchName,
            Year = year,
            Month = month,
            TotalCashIn = totalIn,
            TotalCashOut = totalOut,
            TotalSales = salesNet < 0 ? -salesNet : salesNet,
            TotalExpenses = expenseNet,
            NetCashFlow = totalIn - totalOut,
            DailyTrend = trend,
        };
    }

    public async Task<List<BranchCashSummaryDto>> GetBranchSummariesAsync(int businessId, DateTime date)
    {
        var dateOnly = date.Date;
        var dayFromUtc = BusinessTime.StartUtc(dateOnly);
        var dayToUtc = BusinessTime.EndUtc(dateOnly);
        var now = DateTime.UtcNow.AddSeconds(1);

        var branches = await _db.Branches.AsNoTracking()
            .Where(b => b.BusinessId == businessId && b.IsActive && !b.IsDeleted)
            .Select(b => new { b.Id, b.Name })
            .ToListAsync();

        // Register sessions relevant to "today": currently open (may span days) or opened/dated today.
        var sessions = await _db.RegisterSessions.AsNoTracking()
            .Where(s => !s.IsDeleted && s.BusinessId == businessId)
            .Where(s => !s.IsClosed
                        || (s.OpenedAt >= dayFromUtc && s.OpenedAt < dayToUtc)
                        || s.SessionDate == dateOnly)
            .Join(
                _db.PosRegisters.AsNoTracking(),
                s => s.PosRegisterId,
                r => r.Id,
                (s, r) => new
                {
                    s.BranchId,
                    s.OpeningBalance,
                    s.IsClosed,
                    s.OpenedAt,
                    r.LinkedCashAccountId,
                })
            .ToListAsync();

        var results = new List<BranchCashSummaryDto>(branches.Count);
        foreach (var branch in branches)
        {
            var branchSessions = sessions.Where(s => s.BranchId == branch.Id).ToList();
            var openSessions = branchSessions.Where(s => !s.IsClosed).ToList();

            decimal opening = 0, cashIn = 0, cashOut = 0;
            foreach (var s in openSessions)
            {
                // Session-scoped GL (CreatedAt based) so it matches the register dashboard exactly.
                var gl = await _glReporting.GetGlCashAccountSessionSummaryAsync(
                    s.LinkedCashAccountId, branch.Id, s.OpenedAt, now);
                opening += s.OpeningBalance;
                cashIn += gl.CashIn + gl.CashSales;
                cashOut += gl.CashOut + gl.Expenses;
            }

            var status = openSessions.Count > 0
                ? "Open"
                : branchSessions.Count > 0 ? "Closed" : "NotStarted";

            results.Add(new BranchCashSummaryDto
            {
                BranchId = branch.Id,
                BranchName = branch.Name,
                OpeningCash = opening,
                TodayCashIn = cashIn,
                TodayCashOut = cashOut,
                NetPosition = opening + cashIn - cashOut,
                IsOpenForDay = openSessions.Count > 0,
                Status = status,
            });
        }

        return results;
    }

    public async Task<JournalVoucher> AddJournalVoucherAsync(JournalVoucher voucher)
    {
        _db.JournalVouchers.Add(voucher);
        await _db.SaveChangesAsync();
        return voucher;
    }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();

    public async Task<(IReadOnlyList<JournalVoucher> Items, int Total)> ListJournalVouchersAsync(
        int businessId,
        int branchId,
        DateTime? fromDate,
        DateTime? toDate,
        CashFlowTransactionType? transactionType,
        int page,
        int pageSize)
    {
        var query = _db.JournalVouchers
            .AsNoTracking()
            .Where(v => !v.IsDeleted && v.BusinessId == businessId && v.BranchId == branchId);

        if (fromDate.HasValue)
            query = query.Where(v => v.VoucherDate >= BusinessTime.StartUtc(fromDate.Value));

        if (toDate.HasValue)
        {
            var end = BusinessTime.EndUtc(toDate.Value);
            query = query.Where(v => v.VoucherDate < end);
        }

        if (transactionType.HasValue)
            query = query.Where(v => v.TransactionType == transactionType.Value);

        var total = await query.CountAsync();
        var pageNumber = page < 1 ? 1 : page;
        var size = pageSize < 1 ? 25 : pageSize;

        var items = await query
            .OrderByDescending(v => v.VoucherDate)
            .ThenByDescending(v => v.Id)
            .Skip((pageNumber - 1) * size)
            .Take(size)
            .ToListAsync();

        return (items, total);
    }
}
