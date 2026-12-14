using System.Globalization;

namespace AIDispatchLoadPlanner.Models;

/// <summary>12-hour time helpers ("h:mm tt"). Times of day are carried as <see cref="TimeSpan"/>.</summary>
public static class TimeFormat
{
    private const string Pattern = "h:mm tt";

    public static string Format(TimeSpan timeOfDay)
    {
        var wrapped = TimeSpan.FromTicks(((timeOfDay.Ticks % TimeSpan.TicksPerDay) + TimeSpan.TicksPerDay) % TimeSpan.TicksPerDay);
        return new DateTime(2000, 1, 1).Add(wrapped).ToString(Pattern, CultureInfo.InvariantCulture);
    }

    public static bool TryParse(string? text, out TimeSpan timeOfDay)
    {
        timeOfDay = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!DateTime.TryParseExact(text.Trim(), Pattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return false;
        timeOfDay = parsed.TimeOfDay;
        return true;
    }
}
