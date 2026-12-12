using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class StrengthStandardsViewModel : ObservableObject
{
    private readonly IStrengthStandardsService _strengthService;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<StrengthStandardsViewModel> _logger;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetFilterCommand))]
    private string _selectedRankFilter = "Усі";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CalculateTargetCommand))]
    private ExerciseStrengthStandardItemDto? _selectedStandard;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CalculateTargetCommand))]
    private int _targetReps = 5;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AthleteBodyWeightText))]
    private decimal _athleteBodyWeightKg = 75.0m;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BestRelativeRatioText))]
    private decimal _bestRelativeRatio;

    [ObservableProperty]
    private string _overallStrengthRank = "Початківець";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BalanceDistributionText))]
    private int _pushSharePercent = 34;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BalanceDistributionText))]
    private int _pullSharePercent = 33;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BalanceDistributionText))]
    private int _legsSharePercent = 33;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SymmetryScoreText))]
    private int _symmetryScorePercent = 100;

    [ObservableProperty]
    private string _symmetryAdviceText = "—";

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadOverviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetFilterCommand))]
    [NotifyCanExecuteChangedFor(nameof(CalculateTargetCommand))]
    private bool _isBusy;

    public StrengthStandardsViewModel(
        IStrengthStandardsService strengthService,
        CurrentUserSession userSession,
        ILogger<StrengthStandardsViewModel> logger)
    {
        _strengthService = strengthService ?? throw new ArgumentNullException(nameof(strengthService));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _ = LoadOverviewAsync();
    }

    public ObservableCollection<ExerciseStrengthStandardItemDto> ExerciseStandards { get; } = new();

    public IReadOnlyList<string> RankFilterOptions { get; } = new[]
    {
        "Усі",
        "Початківець",
        "Любитель",
        "Атлет",
        "Еліта",
    };

    public IReadOnlyList<int> TargetRepsOptions { get; } = new[] { 1, 3, 5, 8, 10, 12, 15 };

    public string AthleteBodyWeightText => string.Create(
        CultureInfo.InvariantCulture,
        $"{AthleteBodyWeightKg:0.#} кг");

    public string BestRelativeRatioText => string.Create(
        CultureInfo.InvariantCulture,
        $"{BestRelativeRatio:0.00}x власної ваги");

    public string BalanceDistributionText =>
        $"Push: {PushSharePercent}% · Pull: {PullSharePercent}% · Legs: {LegsSharePercent}%";

    public string SymmetryScoreText => $"{SymmetryScorePercent}%";

    [RelayCommand(CanExecute = nameof(CanLoadOverview))]
    public async Task LoadOverviewAsync()
    {
        await LoadOverviewInternalAsync(preserveStatus: false);
    }

    [RelayCommand(CanExecute = nameof(CanResetFilter))]
    public async Task ResetFilterAsync()
    {
        SelectedRankFilter = "Усі";
        await LoadOverviewInternalAsync(preserveStatus: false);
    }

    [RelayCommand(CanExecute = nameof(CanCalculateTarget))]
    public async Task CalculateTargetAsync()
    {
        if (SelectedStandard is null)
        {
            return;
        }

        ErrorMessage = null;
        StatusMessage = null;
        IsBusy = true;

        try
        {
            var result = await _strengthService.CalculateNextStandardTargetAsync(
                _userSession.UserId,
                SelectedStandard.ExerciseId,
                TargetReps);

            if (!result.IsSuccess || result.Value is null)
            {
                _logger.LogWarning(
                    "Помилка розрахунку цільової робочої ваги для UserId={UserId}, ExerciseId={ExerciseId}: [{ErrorCode}] {Message}",
                    _userSession.UserId,
                    SelectedStandard.ExerciseId,
                    result.ErrorCode,
                    result.Message);
                ErrorMessage = result.Message ?? "Не вдалося розрахувати цільову робочу вагу.";
                return;
            }

            StatusMessage = result.Value.PlanSummaryText;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непередбачена помилка при розрахунку цільової ваги");
            ErrorMessage = "Не вдалося виконати розрахунок робочої ваги.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanLoadOverview() => !IsBusy;

    private bool CanResetFilter() => !IsBusy && !string.Equals(SelectedRankFilter, "Усі", StringComparison.OrdinalIgnoreCase);

    private bool CanCalculateTarget() => !IsBusy && SelectedStandard is not null && TargetReps is >= 1 and <= 20;

    partial void OnSelectedRankFilterChanged(string value)
    {
        _ = LoadOverviewInternalAsync(preserveStatus: false);
    }

    private async Task LoadOverviewInternalAsync(bool preserveStatus)
    {
        if (IsBusy)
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
            var result = await _strengthService.GetStrengthStandardsOverviewAsync(
                _userSession.UserId,
                SelectedRankFilter);

            if (!result.IsSuccess || result.Value is null)
            {
                _logger.LogWarning(
                    "Помилка завантаження силових стандартів для UserId={UserId}: [{ErrorCode}] {Message}",
                    _userSession.UserId,
                    result.ErrorCode,
                    result.Message);
                ErrorMessage = result.Message ?? "Не вдалося завантажити силові стандарти та симетрію.";
                return;
            }

            var overview = result.Value;
            AthleteBodyWeightKg = overview.AthleteBodyWeightKg;
            BestRelativeRatio = overview.BestRelativeRatio;
            OverallStrengthRank = overview.OverallStrengthRank;
            PushSharePercent = overview.PushSharePercent;
            PullSharePercent = overview.PullSharePercent;
            LegsSharePercent = overview.LegsSharePercent;
            SymmetryScorePercent = overview.SymmetryScorePercent;
            SymmetryAdviceText = overview.SymmetryAdviceText;

            ExerciseStandards.Clear();
            foreach (var item in overview.ExerciseStandards)
            {
                ExerciseStandards.Add(item);
            }

            SelectedStandard ??= ExerciseStandards.FirstOrDefault();

            if (!preserveStatus)
            {
                StatusMessage = $"Атлет: {_userSession.UserName} ({AthleteBodyWeightText}) • Силовий розряд: {OverallStrengthRank} • Симетрія: {SymmetryScorePercent}%";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження вікна силових стандартів");
            ErrorMessage = "Сталася помилка при завантаженні силових стандартів та симетрії.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
