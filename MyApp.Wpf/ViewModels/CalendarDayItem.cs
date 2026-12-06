namespace MyApp.Wpf.ViewModels;

public sealed record CalendarDayItem(
    DateTime Date,
    bool IsCurrentMonth,
    bool IsToday,
    int PlannedCount,
    int CompletedCount)
{
    public int DayNumber => Date.Day;

    public bool HasPlanned => PlannedCount > 0;

    public bool HasCompleted => CompletedCount > 0;

    public bool IsRestDay => PlannedCount == 0 && CompletedCount == 0;

    public string MarkText => (CompletedCount, PlannedCount) switch
    {
        (> 0, > 0) => $"✓{CompletedCount} ●{PlannedCount}",
        (> 0, _) => $"✓ {CompletedCount}",
        (_, > 0) => $"● {PlannedCount}",
        _ => string.Empty,
    };

    public string ToolTipText =>
        IsRestDay
            ? $"{Date:dd.MM.yyyy}: день відпочинку"
            : $"{Date:dd.MM.yyyy}: заплановано {PlannedCount}, виконано {CompletedCount}";
}
