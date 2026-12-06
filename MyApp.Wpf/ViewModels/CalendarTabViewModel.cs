using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Domain.Enums;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class CalendarTabViewModel : ObservableObject
{
    private const int DaysInWeek = 7;
    private const int CalendarCells = 42;
    private const int UpcomingSessionsLimit = 5;

    private readonly IWorkoutSessionService _sessionService;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<CalendarTabViewModel> _logger;

    private IReadOnlyList<WorkoutSessionItemDto> _sessions = Array.Empty<WorkoutSessionItemDto>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MonthTitle))]
    private DateTime _visibleMonth = FirstDayOfMonth(DateTime.Today);

    [ObservableProperty]
    private int _monthTotalCount;

    [ObservableProperty]
    private int _monthPlannedCount;

    [ObservableProperty]
    private int _monthCompletedCount;

    [ObservableProperty]
    private string? _errorMessage;

    public CalendarTabViewModel(
        IWorkoutSessionService sessionService,
        CurrentUserSession userSession,
        ILogger<CalendarTabViewModel> logger)
    {
        _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        BuildMonth();
    }

    public ObservableCollection<WorkoutSessionItemDto> UpcomingSessions { get; } = new();

    public ObservableCollection<CalendarDayItem> Days { get; } = new();

    public IReadOnlyList<string> WeekDayNames { get; } = new[] { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

    public string MonthTitle => VisibleMonth.ToString("MMMM yyyy", new CultureInfo("uk-UA"));

    [RelayCommand]
    public async Task LoadAsync()
    {
        ErrorMessage = null;

        try
        {
            _sessions = await _sessionService.GetUserSessionsAsync(_userSession.UserId, null);
            BuildMonth();
            BuildUpcoming();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження календаря тренувань");
            ErrorMessage = "Не вдалося завантажити календар тренувань.";
        }
    }

    private static DateTime FirstDayOfMonth(DateTime date) => new(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Local);

    [RelayCommand]
    private void PreviousMonth()
    {
        VisibleMonth = VisibleMonth.AddMonths(-1);
        BuildMonth();
    }

    [RelayCommand]
    private void NextMonth()
    {
        VisibleMonth = VisibleMonth.AddMonths(1);
        BuildMonth();
    }

    [RelayCommand]
    private void CurrentMonth()
    {
        VisibleMonth = FirstDayOfMonth(DateTime.Today);
        BuildMonth();
    }

    private void BuildMonth()
    {
        // Тиждень починається з понеділка: зсув першого дня місяця від початку рядка
        int offset = ((int)VisibleMonth.DayOfWeek + DaysInWeek - 1) % DaysInWeek;
        DateTime gridStart = VisibleMonth.AddDays(-offset);
        DateTime today = DateTime.Today;

        Days.Clear();
        for (int i = 0; i < CalendarCells; i++)
        {
            DateTime date = gridStart.AddDays(i);
            var daySessions = _sessions.Where(s => s.ScheduledDate.Date == date).ToList();

            Days.Add(new CalendarDayItem(
                date,
                date.Month == VisibleMonth.Month,
                date == today,
                daySessions.Count(s => s.Status == SessionStatus.Planned),
                daySessions.Count(s => s.Status == SessionStatus.Completed)));
        }

        var monthSessions = _sessions
            .Where(s => s.ScheduledDate.Year == VisibleMonth.Year && s.ScheduledDate.Month == VisibleMonth.Month)
            .ToList();

        MonthTotalCount = monthSessions.Count;
        MonthPlannedCount = monthSessions.Count(s => s.Status == SessionStatus.Planned);
        MonthCompletedCount = monthSessions.Count(s => s.Status == SessionStatus.Completed);
    }

    private void BuildUpcoming()
    {
        DateTime today = DateTime.Today;

        UpcomingSessions.Clear();
        foreach (var session in _sessions
            .Where(s => s.Status == SessionStatus.Planned && s.ScheduledDate.Date >= today)
            .OrderBy(s => s.ScheduledDate)
            .Take(UpcomingSessionsLimit))
        {
            UpcomingSessions.Add(session);
        }
    }
}
