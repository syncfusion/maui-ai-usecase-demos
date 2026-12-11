namespace SmartVehicleCare;

/// <summary>
/// The single clock for the sample. Every "today" and "now" comes from here, so the demo
/// data, overdue checks, day counts sent to the AI and the calendar all use the same fixed date.
/// </summary>
public static class AppClock
{
    public static readonly DateTime DemoDate = new(2026, 12, 10);

    public static DateTime Today => DemoDate;

    public static DateTime Now => DemoDate.AddHours(10);
}
