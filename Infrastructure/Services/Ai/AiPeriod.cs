using POSSystem.Domain;
using System.Globalization;
using POSSystem.Application.Ai.DTOs;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>
/// The optional "from" and "to" dates of a function. Days are the shop's days, as on the report screens,
/// so the assistant and the screens give the same figures.
/// </summary>
internal readonly record struct AiPeriod(DateTime From, DateTime To)
{
    public static readonly IReadOnlyList<AiFunctionParameter> Parameters =
    [
        new("from", "First day, yyyy-MM-dd. Leave out both dates for today.", Required: false),
        new("to", "Last day (included), yyyy-MM-dd. Leave out for a single day.", Required: false)
    ];

    /// <summary>For rankings and price changes, where one day says little: without dates, the month so far.</summary>
    public static readonly IReadOnlyList<AiFunctionParameter> MonthParameters =
    [
        new("from", "First day, yyyy-MM-dd. Leave out both dates for this month; for today give today's date.", Required: false),
        new("to", "Last day (included), yyyy-MM-dd. Leave out for a single day.", Required: false)
    ];

    public static IReadOnlyDictionary<string, string> OrThisMonth(IReadOnlyDictionary<string, string> arguments)
    {
        if (arguments.ContainsKey("from") || arguments.ContainsKey("to"))
            return arguments;

        var today = BusinessTime.Today;
        return new Dictionary<string, string>(arguments)
        {
            ["from"] = new DateTime(today.Year, today.Month, 1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["to"] = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };
    }

    /// <summary>For figures that are shown next to an earlier period.</summary>
    public static readonly IReadOnlyList<AiFunctionParameter> ComparedParameters =
    [
        .. Parameters,
        new("compareFrom", "First day of the period to compare with, yyyy-MM-dd. Leave out to use the period before.", Required: false),
        new("compareTo", "Last day of that period, yyyy-MM-dd.", Required: false)
    ];

    /// <summary>
    /// The period to compare with. A month so far is set against the same days of last month, a year so far
    /// against the same days of last year, anything else against the same number of days just before it.
    /// </summary>
    public AiPeriod Previous()
    {
        if (From.Day == 1 && From.Year == To.Year && From.Month == To.Month)
        {
            var from = From.AddMonths(-1);
            var wholeMonth = To.AddDays(1).Day == 1;
            return new AiPeriod(from, wholeMonth ? From.AddDays(-1) : To.AddMonths(-1));
        }

        if (From.DayOfYear == 1 && From.Year == To.Year)
            return new AiPeriod(From.AddYears(-1), To.AddYears(-1));

        var days = (To - From).Days + 1;
        return new AiPeriod(From.AddDays(-days), From.AddDays(-1));
    }

    public static bool TryReadComparison(
        IReadOnlyDictionary<string, string> arguments, AiPeriod period, out AiPeriod previous, out AiFunctionResult? error)
    {
        arguments.TryGetValue("compareFrom", out var from);
        arguments.TryGetValue("compareTo", out var to);
        if (string.IsNullOrWhiteSpace(from) && string.IsNullOrWhiteSpace(to))
        {
            previous = period.Previous();
            error = null;
            return true;
        }

        return TryRead(
            new Dictionary<string, string> { ["from"] = from ?? string.Empty, ["to"] = to ?? string.Empty },
            out previous, out error);
    }

    /// <summary>Null when there is nothing to compare with.</summary>
    public static decimal? ChangePercent(decimal current, decimal previous) =>
        previous == 0m ? null : Math.Round((current - previous) / Math.Abs(previous) * 100m, 1);

    public DateTime ToExclusive => To.AddDays(1);
    public string FromText => From.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string ToText => To.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static bool TryRead(IReadOnlyDictionary<string, string> arguments, out AiPeriod period, out AiFunctionResult? error)
    {
        period = default;
        error = null;

        if (!TryReadDate(arguments, "from", out var from) || !TryReadDate(arguments, "to", out var to))
        {
            error = AiFunctionResult.Fail(AiFunctionStatus.BadRequest,
                "Dates must be written as yyyy-MM-dd.", "Date yyyy-MM-dd format mein likhein.");
            return false;
        }

        var today = BusinessTime.Today;
        var first = from ?? to ?? today;
        var last = to ?? (from is null ? today : first);
        if (first > last)
        {
            error = AiFunctionResult.Fail(AiFunctionStatus.BadRequest,
                "The first date is after the last date.", "Shuru ki date aakhri date ke baad hai.");
            return false;
        }

        period = new AiPeriod(first, last);
        return true;
    }

    private static bool TryReadDate(IReadOnlyDictionary<string, string> arguments, string name, out DateTime? date)
    {
        date = null;
        if (!arguments.TryGetValue(name, out var text) || string.IsNullOrWhiteSpace(text))
            return true;

        if (!DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            || value.Year < 2000 || value.Year > 2100)
            return false;

        date = value;
        return true;
    }
}
