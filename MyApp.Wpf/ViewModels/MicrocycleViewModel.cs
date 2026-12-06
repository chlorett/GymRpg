using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class MicrocycleViewModel : ObservableObject
{
    private const int MinCycleValue = 1;
    private const int MaxCycleValue = 7;

    private readonly IWorkoutSessionService _sessionService;
    private readonly IWorkoutTemplateService _templateService;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<MicrocycleViewModel> _logger;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedTemplateName))]
    [NotifyCanExecuteChangedFor(nameof(GenerateMicrocycleCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateSchemeCommand))]
    private MicrocycleTemplateItemDto? _selectedTemplate;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateSchemeCommand))]
    private TemplateExerciseItemDto? _selectedExercise;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateSchemeCommand))]
    private string _editSets = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateSchemeCommand))]
    private string _editReps = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateMicrocycleCommand))]
    private DateTime? _startDate = DateTime.Today;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateMicrocycleCommand))]
    private int _sessionsCount = 3;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateMicrocycleCommand))]
    private int _intervalDays = 2;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateMicrocycleCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateSchemeCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    private bool _isBusy;

    public MicrocycleViewModel(
        IWorkoutSessionService sessionService,
        IWorkoutTemplateService templateService,
        CurrentUserSession userSession,
        ILogger<MicrocycleViewModel> logger)
    {
        _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
        _templateService = templateService ?? throw new ArgumentNullException(nameof(templateService));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Дані підтягуються самі, коли відкривається вікно (code-behind для цього не потрібен)
        _ = RefreshCommand.ExecuteAsync(null);
    }

    public ObservableCollection<MicrocycleTemplateItemDto> Templates { get; } = new();

    public ObservableCollection<TemplateExerciseItemDto> TemplateExercises { get; } = new();

    public ObservableCollection<WorkoutSessionItemDto> UpcomingSessions { get; } = new();

    // Варіанти 1..7 для випадаючих списків: некоректне число обрати неможливо
    public IReadOnlyList<int> CycleValues { get; } =
        Enumerable.Range(MinCycleValue, MaxCycleValue).ToArray();

    public string SelectedTemplateName => SelectedTemplate?.Name ?? "—";

    private static bool IsNumber(string? text) =>
        int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

    // Нечисловий ввід стає 0, а сервіс сам поверне зрозумілу помилку валідації.
    private static int ParseOrZero(string? text) =>
        int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

    // Коли обрали інший шаблон: показуємо його вправи
    partial void OnSelectedTemplateChanged(MicrocycleTemplateItemDto? value)
    {
        TemplateExercises.Clear();
        if (value is not null)
        {
            foreach (var exercise in value.Exercises)
            {
                TemplateExercises.Add(exercise);
            }
        }

        SelectedExercise = null;
    }

    // Коли обрали вправу: підставляємо її поточні підходи й повторення в поля
    partial void OnSelectedExerciseChanged(TemplateExerciseItemDto? value)
    {
        if (value is null)
        {
            return;
        }

        EditSets = value.TargetSets.ToString(CultureInfo.InvariantCulture);
        EditReps = value.TargetReps.ToString(CultureInfo.InvariantCulture);
    }

    private bool CanGenerateMicrocycle() =>
        !IsBusy
        && SelectedTemplate is not null
        && StartDate is not null
        && SessionsCount is >= MinCycleValue and <= MaxCycleValue
        && IntervalDays is >= MinCycleValue and <= MaxCycleValue;

    private bool CanUpdateScheme() =>
        !IsBusy
        && SelectedTemplate is not null
        && SelectedExercise is not null
        && IsNumber(EditSets)
        && IsNumber(EditReps);

    private bool CanRefresh() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            await LoadOverviewAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження планувальника мікроциклів");
            ErrorMessage = "Не вдалося завантажити планувальник мікроциклів.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGenerateMicrocycle))]
    private async Task GenerateMicrocycleAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        IsBusy = true;

        try
        {
            var request = new GenerateMicrocycleRequest(
                _userSession.UserId,
                SelectedTemplate?.TemplateId ?? 0,
                StartDate ?? default,
                SessionsCount,
                IntervalDays);

            var result = await _sessionService.GenerateMicrocycleSessionsAsync(request);
            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.Message ?? "Не вдалося згенерувати мікроцикл.";
                return;
            }

            string dates = string.Join(
                ", ",
                result.Value.ScheduledDates.Select(d => d.ToString("dd.MM", CultureInfo.InvariantCulture)));
            StatusMessage = $"Створено сесій: {result.Value.SessionsCreated} ({dates}).";

            await LoadOverviewAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непередбачена помилка при генерації мікроциклу");
            ErrorMessage = "Сталася помилка під час генерації мікроциклу.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUpdateScheme))]
    private async Task UpdateSchemeAsync()
    {
        if (SelectedTemplate is null || SelectedExercise is null)
        {
            return;
        }

        ErrorMessage = null;
        StatusMessage = null;
        IsBusy = true;

        try
        {
            var request = new UpdateTemplateSchemeRequest(
                _userSession.TrainerId,
                SelectedTemplate.TemplateId,
                SelectedExercise.ExerciseId,
                ParseOrZero(EditSets),
                ParseOrZero(EditReps));

            var result = await _templateService.UpdateTemplateExerciseSchemeAsync(request);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message ?? "Не вдалося оновити схему вправи.";
                return;
            }

            StatusMessage = "Схему вправи оновлено.";
            await LoadOverviewAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непередбачена помилка при зміні схеми вправи");
            ErrorMessage = "Сталася помилка під час збереження схеми.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadOverviewAsync()
    {
        int previousTemplateId = SelectedTemplate?.TemplateId ?? 0;
        int previousExerciseId = SelectedExercise?.ExerciseId ?? 0;

        var result = await _sessionService.GetMicrocycleTemplatesOverviewAsync(
            _userSession.UserId,
            _userSession.TrainerId);
        if (!result.IsSuccess || result.Value is null)
        {
            ErrorMessage = result.Message ?? "Не вдалося завантажити дані.";
            return;
        }

        Templates.Clear();
        foreach (var template in result.Value.Templates)
        {
            Templates.Add(template);
        }

        UpcomingSessions.Clear();
        foreach (var session in result.Value.UpcomingSessions)
        {
            UpcomingSessions.Add(session);
        }

        // Повертаємо вибір, який був до оновлення (або беремо перший шаблон)
        SelectedTemplate = Templates.FirstOrDefault(t => t.TemplateId == previousTemplateId)
            ?? Templates.FirstOrDefault();
        SelectedExercise = TemplateExercises.FirstOrDefault(e => e.ExerciseId == previousExerciseId);
    }
}