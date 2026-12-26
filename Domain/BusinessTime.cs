namespace POSSystem.Domain;

/// <summary>
/// The business day in the shop's time zone. Moments are stored in UTC; dates a user picks are stored as
/// midnight of that date. The UTC range of a day holds both, as long as the zone is not behind UTC.
/// Methods taking a "day" expect the date as the shop sees it.
/// </summary>
public static class BusinessTime
{
    public const string DefaultTimeZoneId = "Asia/Karachi";

    /// <summary>Distance of the shop's time from UTC. Set once at startup.</summary>
    public static TimeSpan Offset { get; private set; } = TimeSpan.FromHours(5);

    /// <summary>For database queries: add this to a UTC column to get the shop's date and time.</summary>
    public static int OffsetMinutes => (int)Offset.TotalMinutes;

    public static void Use(string? timeZoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(
            string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZoneId : timeZoneId.Trim());
        if (zone.BaseUtcOffset < TimeSpan.Zero)
            throw new InvalidOperationException("Time zones behind UTC are not supported.");

        Offset = zone.BaseUtcOffset;
    }

    public static DateTime Today => DayOf(DateTime.UtcNow);

    /// <summary>The shop's date and time for a UTC moment.</summary>
    public static DateTime ToLocal(DateTime utc) => utc.Add(Offset);

    public static DateTime DayOf(DateTime utc) => ToLocal(utc).Date;

    /// <summary>The UTC moment the day begins.</summary>
    public static DateTime StartUtc(DateTime day) => day.Date.Subtract(Offset);

    /// <summary>The UTC moment the next day begins; compare with "less than".</summary>
    public static DateTime EndUtc(DateTime day) => StartUtc(day).AddDays(1);
}
