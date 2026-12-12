using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class RecoveryViewModel : ObservableObject
{
    private const int DefaultDeloadPercent = 30;

    private readonly IRecoveryService _recoveryService;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<RecoveryViewModel> _logger;

    [ObservableProperty]
    private int _selectedPeriodDays = 7;

    [ObservableProperty]
    private int _currentStreakDays;

    [ObservableProperty]
    private int _bestStreakDays;

    [ObservableProperty]
    private int _workoutsInPeriod;

    [ObservableProperty]
    private int _totalSetsInPeriod;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalVolumeInPeriodText))]
    private decimal _totalVolumeInPeriodKg;

    [ObservableProperty]
    private int _earnedXpInPeriod;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReadinessScoreText))]
    private int _readinessScorePercent = 100;

    [ObservableProperty]
    private string _readinessSummaryText = "—";

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadOverviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApplyDeloadCommand))]
    private bool _isBusy;

    public RecoveryViewModel(
        IRecoveryService recoveryService,
        CurrentUserSession userSession,
        ILogger<RecoveryViewModel> logger)
    {
        _recoveryService = recoveryService ?? throw new ArgumentNullException(nameof(recoveryService));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _ = LoadOverviewAsync();
    }

    public ObservableCollection<MuscleRecoveryStatusItemDto> MuscleRecoveryItems { get; } = new();

    public IReadOnlyList<int> PeriodDayOptions { get; } = new[] { 7, 14, 30 };

    public string TotalVolumeInPeriodText => string.Create(
        CultureInfo.InvariantCulture,
        $"{TotalVolumeInPeriodKg:0.#} кг");

    public string ReadinessScoreText => $"{ReadinessScorePercent}%";

    [RelayCommand(CanExecute = nameof(CanExecuteCommands))]
    public async Task LoadOverviewAsync()
    {
        await LoadOverviewInternalAsync(preserveStatus: false);
    }

    [RelayCommand(CanExecute = nameof(CanExecuteCommands))]
    public async Task ApplyDeloadAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        IsBusy = true;

        try
        {
            var result = await _recoveryService.ApplyRecoveryDeloadAsync(
                _userSession.UserId,
                DefaultDeloadPercent);

            if (!result.IsSuccess || result.Value is null)
            {
                _logger.LogWarning(
                    "Помилка проведення Deload для UserId={UserId}: [{ErrorCode}] Field={Field} Message={Message}",
                    _userSession.UserId,
                    result.ErrorCode,
                    result.Field,
                    result.Message);
                ErrorMessage = result.Message ?? "Не вдалося зареєструвати день відновлення.";
                return;
            }

            var deload = result.Value;
            StatusMessage = $"День відновлення (Deload -{deload.ReductionPercent}%) застосовано! Сумарне навантаження знижено з {deload.PreviousTotalLoad:0.#} до {deload.NewTotalLoad:0.#} од. Новий індекс готовності: {deload.NewReadinessScorePercent}%.";
            await LoadOverviewInternalAsync(preserveStatus: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непередбачена помилка під час проведення Deload");
            ErrorMessage = "Не вдалося застосувати відновлення м'язів.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanExecuteCommands() => !IsBusy;

    partial void OnSelectedPeriodDaysChanged(int value)
    {
        _ = LoadOverviewInternalAsync(preserveStatus: false);
    }

    private async Task LoadOverviewInternalAsync(bool preserveStatus)
    {
        if (IsBusy && !preserveStatus)
        {
            return;
        }

        if (!preserveStatus)
        {
            ErrorMessage = null;
        }

        IsBusy = true;

        try
        {
            var result = await _recoveryService.GetRecoveryOverviewAsync(
                _userSession.UserId,
                SelectedPeriodDays);

            if (!result.IsSuccess || result.Value is null)
            {
                _logger.LogWarning(
                    "Помилка валідації при завантаженні активності та відновлення для UserId={UserId}: [{ErrorCode}] {Message}",
                    _userSession.UserId,
                    result.ErrorCode,
                    result.Message);
                ErrorMessage = result.Message ?? "Не вдалося завантажити показники активності та відновлення.";
                return;
            }

            var overview = result.Value;
            CurrentStreakDays = overview.CurrentStreakDays;
            BestStreakDays = overview.BestStreakDays;
            WorkoutsInPeriod = overview.WorkoutsInPeriod;
            TotalSetsInPeriod = overview.TotalSetsInPeriod;
            TotalVolumeInPeriodKg = overview.TotalVolumeInPeriodKg;
            EarnedXpInPeriod = overview.EarnedXpInPeriod;
            ReadinessScorePercent = overview.ReadinessScorePercent;
            ReadinessSummaryText = overview.ReadinessSummaryText;

            MuscleRecoveryItems.Clear();
            foreach (var item in overview.MuscleRecoveryItems)
            {
                MuscleRecoveryItems.Add(item);
            }

            if (!preserveStatus)
            {
                StatusMessage = $"Атлет: {_userSession.UserName} • Період: {SelectedPeriodDays} дн. • Серія: {CurrentStreakDays} дн. (рекорд {BestStreakDays} дн.) • Готовність: {ReadinessScorePercent}%";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження вікна активності та відновлення");
            ErrorMessage = "Сталася помилка при завантаженні даних активності та відновлення.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
