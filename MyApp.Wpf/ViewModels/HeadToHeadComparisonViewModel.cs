using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class HeadToHeadComparisonViewModel : ObservableObject
{
    private const string NoValue = "—";

    private readonly IHeadToHeadComparisonService _service;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<HeadToHeadComparisonViewModel> _logger;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AthleteSummaryText))]
    private AthleteComparisonCardDto? _athleteCard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpponentSummaryText))]
    private AthleteComparisonCardDto? _opponentCard;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompareAthletesCommand))]
    private OpponentOptionDto? _selectedOpponent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(XpDifferenceText))]
    private long _xpDifference;

    [ObservableProperty]
    private string _advantageText = "Оберіть суперника для порівняння.";

    [ObservableProperty]
    private string _duelStatusText = NoValue;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompareGymsCommand))]
    private GymDto? _firstSelectedGym;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompareGymsCommand))]
    private GymDto? _secondSelectedGym;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FirstGymSummaryText))]
    [NotifyPropertyChangedFor(nameof(SecondGymSummaryText))]
    [NotifyPropertyChangedFor(nameof(GymDifferenceText))]
    private GymHeadToHeadResultDto? _gymResult;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompareAthletesCommand))]
    [NotifyCanExecuteChangedFor(nameof(CompareGymsCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    private bool _isBusy;

    public HeadToHeadComparisonViewModel(
        IHeadToHeadComparisonService service,
        CurrentUserSession userSession,
        ILogger<HeadToHeadComparisonViewModel> logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _ = RefreshAsync();
    }

    public ObservableCollection<OpponentOptionDto> Opponents { get; } = new();

    public ObservableCollection<GymDto> Gyms { get; } = new();

    public string AthleteSummaryText => BuildCardText(AthleteCard);

    public string OpponentSummaryText => BuildCardText(OpponentCard);

    public string XpDifferenceText => XpDifference > 0 ? $"+{XpDifference} XP" : $"{XpDifference} XP";

    public string FirstGymSummaryText => BuildGymText(GymResult?.First);

    public string SecondGymSummaryText => BuildGymText(GymResult?.Second);

    public string GymDifferenceText => GymResult is null
        ? NoValue
        : $"Різниця: {GymResult.TotalXpDifference} XP (сумарно), {GymResult.AverageXpDifference} XP (середній)";

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    public async Task RefreshAsync()
    {
        await LoadOverviewAsync(_userSession.UserId, SelectedOpponent?.UserId);
    }

    [RelayCommand(CanExecute = nameof(CanCompareAthletes))]
    public async Task CompareAthletesAsync()
    {
        if (SelectedOpponent is null)
        {
            return;
        }

        await LoadOverviewAsync(_userSession.UserId, SelectedOpponent.UserId);
    }

    [RelayCommand(CanExecute = nameof(CanCompareGyms))]
    public async Task CompareGymsAsync()
    {
        if (FirstSelectedGym is null || SecondSelectedGym is null)
        {
            return;
        }

        ErrorMessage = null;
        StatusMessage = null;
        IsBusy = true;

        try
        {
            var result = await _service.CompareGymsHeadToHeadAsync(FirstSelectedGym.Id, SecondSelectedGym.Id);
            if (!result.IsSuccess || result.Value is null)
            {
                _logger.LogWarning(
                    "Клубну дуель відхилено: [{ErrorCode}] {Message}",
                    result.ErrorCode,
                    result.Message);
                ErrorMessage = result.Message ?? "Не вдалося провести дуель спортзалів.";
                return;
            }

            GymResult = result.Value;
            StatusMessage = result.Value.SummaryText;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непередбачена помилка клубної дуелі");
            ErrorMessage = "Сталася помилка при проведенні дуелі спортзалів.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string BuildCardText(AthleteComparisonCardDto? card) => card is null
        ? NoValue
        : $"{card.Username}\nДивізіон: {card.DivisionName} · Зал: {card.GymName}\nXP: {card.Xp} · Рівень: {card.Level}";

    private static string BuildGymText(GymDuelSideDto? side) => side is null
        ? NoValue
        : $"{side.GymName} ({side.RegionName})\nАтлетів: {side.ActiveAthletes} · Лідер: {side.LeaderNickname}\nСумарно: {side.TotalXp} XP · Середній: {side.AverageXp} XP";

    private bool CanRefresh() => !IsBusy;

    private bool CanCompareAthletes() => !IsBusy && SelectedOpponent is not null;

    private bool CanCompareGyms() =>
        !IsBusy
        && FirstSelectedGym is not null
        && SecondSelectedGym is not null
        && FirstSelectedGym.Id != SecondSelectedGym.Id;

    private async Task LoadOverviewAsync(int userId, int? opponentUserId)
    {
        ErrorMessage = null;
        StatusMessage = null;
        IsBusy = true;

        try
        {
            var result = await _service.GetComparisonOverviewAsync(userId, opponentUserId);
            if (!result.IsSuccess || result.Value is null)
            {
                _logger.LogWarning(
                    "Порівняння атлетів відхилено для UserId={UserId}: [{ErrorCode}] {Message}",
                    userId,
                    result.ErrorCode,
                    result.Message);
                ErrorMessage = result.Message ?? "Не вдалося виконати порівняння.";
                return;
            }

            Apply(result.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непередбачена помилка завантаження порівняння");
            ErrorMessage = "Сталася помилка при завантаженні порівняння.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Apply(AthleteComparisonOverviewDto overview)
    {
        var selectedOpponentId = overview.Opponent?.UserId ?? SelectedOpponent?.UserId;
        var firstGymId = FirstSelectedGym?.Id;
        var secondGymId = SecondSelectedGym?.Id;

        Opponents.Clear();
        foreach (var option in overview.Opponents)
        {
            Opponents.Add(option);
        }

        Gyms.Clear();
        foreach (var gym in overview.Gyms)
        {
            Gyms.Add(gym);
        }

        SelectedOpponent = Opponents.FirstOrDefault(o => o.UserId == selectedOpponentId);
        FirstSelectedGym = Gyms.FirstOrDefault(g => g.Id == firstGymId);
        SecondSelectedGym = Gyms.FirstOrDefault(g => g.Id == secondGymId);

        AthleteCard = overview.Athlete;
        OpponentCard = overview.Opponent;
        XpDifference = overview.XpDifference;
        AdvantageText = overview.AdvantageText;
        DuelStatusText = overview.StatusText;
        StatusMessage = overview.Opponent is null ? null : overview.StatusText;
    }
}
