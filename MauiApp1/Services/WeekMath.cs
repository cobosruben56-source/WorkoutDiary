namespace MauiApp1.Services;

public static class WeekMath
{
    /// <summary>Monday of the week that contains <paramref name="date"/>.</summary>
    public static DateTime GetWeekStart(DateTime date)
    {
        int offset = ((int)date.DayOfWeek + 6) % 7; // Monday = 0 … Sunday = 6
        return date.Date.AddDays(-offset);
    }

    public static (DateTime From, DateTime To) GetWeekRange(DateTime date)
    {
        var monday = GetWeekStart(date);
        return (monday, monday.AddDays(7));
    }
}
