using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Domain.Entities;

namespace MyApp.Application.Services;

public sealed class HeadToHeadComparisonService : IHeadToHeadComparisonService
{
    private const string NoValue = "—";
    private const string PickOpponentText = "Оберіть суперника для порівняння.";

    private readonly IUserRepository _users;
    private readonly IUserProgressRepository _progress;
    private readonly ILogger<HeadToHeadComparisonService> _logger;

    public HeadToHeadComparisonService(
        IUserRepository users,
        IUserProgressRepository progress,
        ILogger<HeadToHeadComparisonService> logger)
    {
        _users = users ?? throw new ArgumentNullException(nameof(users));
        _progress = progress ?? throw new ArgumentNullException(nameof(progress));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<OperationResult<AthleteComparisonOverviewDto>> GetComparisonOverviewAsync(
        int userId,
        int? opponentUserId = null,
        CancellationToken ct = default)
    {
        var invalid = ValidateOverviewInput(userId, opponentUserId);
        if (invalid is not null)
        {
            return Reject(invalid);
        }

        var user = await _users.GetByIdAsync(userId, ct);
        if (user is null)
        {
            return Reject(OperationResult.Fail<AthleteComparisonOverviewDto>(
                ErrorCodes.UserNotFound,
                nameof(userId),
                "Користувача не знайдено."));
        }

        User? opponent = null;
        if (opponentUserId is { } opponentId)
        {
            opponent = await _users.GetByIdAsync(opponentId, ct);
            var opponentError = ValidateOpponent(opponent);
            if (opponentError is not null)
            {
                return Reject(opponentError);
            }
        }

        var gyms = await _users.GetGymsAsync(ct);
        var divisions = await _users.GetDivisionsAsync(ct);
        var athleteCard = await BuildCardAsync(user, gyms, divisions, ct);
        var opponentCard = opponent is null ? null : await BuildCardAsync(opponent, gyms, divisions, ct);
        var summary = BuildComparison(athleteCard, opponentCard);

        var participants = await _progress.GetLeaderboardUsersAsync(ct);
        var gymOptions = gyms
            .Select(g => new GymDto(g.Id, g.RegionId, g.Name))
            .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        _logger.LogInformation(
            "Head-to-head overview loaded for {UserId}: opponent {OpponentUserId}, xp difference {XpDifference}",
            userId,
            opponentUserId,
            summary.XpDifference);

        return OperationResult.Success(new AthleteComparisonOverviewDto(
            athleteCard,
            opponentCard,
            summary.XpDifference,
            summary.LevelDifference,
            summary.AdvantageText,
            summary.StatusText,
            summary.WinnerUserId,
            BuildOpponentOptions(participants, userId),
            gymOptions));
    }

    public async Task<OperationResult<GymHeadToHeadResultDto>> CompareGymsHeadToHeadAsync(
        int firstGymId,
        int secondGymId,
        CancellationToken ct = default)
    {
        var invalid = ValidateGymIds(firstGymId, secondGymId);
        if (invalid is not null)
        {
            return Reject(invalid);
        }

        var stats = await _users.GetGymClubStatsAsync(null, null, ct);
        var first = stats.FirstOrDefault(s => s.GymId == firstGymId);
        var second = stats.FirstOrDefault(s => s.GymId == secondGymId);
        if (first is null || second is null)
        {
            return Reject(OperationResult.Fail<GymHeadToHeadResultDto>(
                ErrorCodes.GymNotFound,
                first is null ? nameof(firstGymId) : nameof(secondGymId),
                "Обраного спортзалу не існує."));
        }

        var firstSide = ToSide(first);
        var secondSide = ToSide(second);
        var totalWinner = PickWinner(firstSide.TotalXp, secondSide.TotalXp, firstSide.GymId, secondSide.GymId);
        var averageWinner = PickWinner(firstSide.AverageXp, secondSide.AverageXp, firstSide.GymId, secondSide.GymId);
        var winner = totalWinner ?? averageWinner;

        _logger.LogInformation(
            "Gym duel {FirstGymId} vs {SecondGymId}: winner {WinnerGymId}",
            firstGymId,
            secondGymId,
            winner);

        return OperationResult.Success(new GymHeadToHeadResultDto(
            firstSide,
            secondSide,
            firstSide.TotalXp - secondSide.TotalXp,
            firstSide.AverageXp - secondSide.AverageXp,
            totalWinner,
            averageWinner,
            winner,
            BuildGymSummary(firstSide, secondSide, winner, totalWinner is not null)));
    }

    private static bool IsFair(User user) => !user.IsBlocked && !user.IsExcludedFromLeaderboard;

    private static long ReadXp(UserProgress? progress) => Math.Max(0, progress?.Xp ?? 0);

    private static int ReadLevel(UserProgress? progress, long xp) =>
        progress is not null && progress.Level > 0
            ? progress.Level
            : XpCalculator.CalculateLevel((int)Math.Min(xp, int.MaxValue));

    private static OperationResult<AthleteComparisonOverviewDto>? ValidateOverviewInput(int userId, int? opponentUserId)
    {
        if (userId <= 0)
        {
            return OperationResult.Fail<AthleteComparisonOverviewDto>(
                ErrorCodes.ValidationFailed,
                nameof(userId),
                "Некоректний ідентифікатор користувача.");
        }

        if (opponentUserId is <= 0)
        {
            return OperationResult.Fail<AthleteComparisonOverviewDto>(
                ErrorCodes.ValidationFailed,
                nameof(opponentUserId),
                "Некоректний ідентифікатор суперника.");
        }

        return opponentUserId == userId
            ? OperationResult.Fail<AthleteComparisonOverviewDto>(
                ErrorCodes.ValidationFailed,
                nameof(opponentUserId),
                "Не можна порівнювати атлета із самим собою.")
            : null;
    }

    private static OperationResult<AthleteComparisonOverviewDto>? ValidateOpponent(User? opponent)
    {
        if (opponent is null)
        {
            return OperationResult.Fail<AthleteComparisonOverviewDto>(
                ErrorCodes.UserNotFound,
                "opponentUserId",
                "Суперника не знайдено.");
        }

        return IsFair(opponent)
            ? null
            : OperationResult.Fail<AthleteComparisonOverviewDto>(
                ErrorCodes.ModerationAccessDenied,
                "opponentUserId",
                "Порівняння недоступне: акаунт суперника заблоковано або виключено з рейтингу за порушення Fair Play.");
    }

    private static OperationResult<GymHeadToHeadResultDto>? ValidateGymIds(int firstGymId, int secondGymId)
    {
        if (firstGymId <= 0)
        {
            return OperationResult.Fail<GymHeadToHeadResultDto>(
                ErrorCodes.ValidationFailed,
                nameof(firstGymId),
                "Оберіть перший спортзал.");
        }

        if (secondGymId <= 0)
        {
            return OperationResult.Fail<GymHeadToHeadResultDto>(
                ErrorCodes.ValidationFailed,
                nameof(secondGymId),
                "Оберіть другий спортзал.");
        }

        return firstGymId == secondGymId
            ? OperationResult.Fail<GymHeadToHeadResultDto>(
                ErrorCodes.ValidationFailed,
                nameof(secondGymId),
                "Не можна порівнювати спортзал із самим собою.")
            : null;
    }

    private static ComparisonSummary BuildComparison(AthleteComparisonCardDto athlete, AthleteComparisonCardDto? opponent)
    {
        if (opponent is null)
        {
            return new ComparisonSummary(0, 0, PickOpponentText, NoValue, null);
        }

        var xpDifference = athlete.Xp - opponent.Xp;
        var levelDifference = athlete.Level - opponent.Level;
        var winnerUserId = PickAthleteWinner(athlete, opponent, xpDifference, levelDifference);

        string advantage;
        if (xpDifference > 0)
        {
            advantage = $"Ви попереду на {xpDifference} XP.";
        }
        else if (xpDifference < 0)
        {
            advantage = $"Суперник {opponent.Username} попереду на {-xpDifference} XP.";
        }
        else
        {
            advantage = "XP порівну.";
        }

        string status;
        if (winnerUserId == athlete.UserId)
        {
            status = "Ви перемагаєте у дуелі.";
        }
        else if (winnerUserId == opponent.UserId)
        {
            status = $"У дуелі перемагає {opponent.Username}.";
        }
        else
        {
            status = "Нічия.";
        }

        return new ComparisonSummary(xpDifference, levelDifference, advantage, status, winnerUserId);
    }

    private static int? PickAthleteWinner(
        AthleteComparisonCardDto athlete,
        AthleteComparisonCardDto opponent,
        long xpDifference,
        int levelDifference)
    {
        if (xpDifference != 0)
        {
            return xpDifference > 0 ? athlete.UserId : opponent.UserId;
        }

        if (levelDifference != 0)
        {
            return levelDifference > 0 ? athlete.UserId : opponent.UserId;
        }

        return null;
    }

    private static int? PickWinner(long first, long second, int firstId, int secondId)
    {
        if (first == second)
        {
            return null;
        }

        return first > second ? firstId : secondId;
    }

    private static GymDuelSideDto ToSide(GymClubStatsDto stats)
    {
        var average = stats.ActiveAthletes <= 0
            ? 0
            : (long)Math.Round((double)stats.TotalXp / stats.ActiveAthletes, MidpointRounding.AwayFromZero);

        return new GymDuelSideDto(
            stats.GymId,
            stats.GymName,
            stats.RegionName,
            stats.ActiveAthletes,
            stats.TotalXp,
            average,
            string.IsNullOrWhiteSpace(stats.LeaderNickname) ? NoValue : stats.LeaderNickname);
    }

    private static string BuildGymSummary(GymDuelSideDto first, GymDuelSideDto second, int? winnerGymId, bool byTotal)
    {
        var scores = $"сумарний XP {first.TotalXp} проти {second.TotalXp}, середній XP {first.AverageXp} проти {second.AverageXp}";
        if (winnerGymId is null)
        {
            return $"Нічия: {scores}.";
        }

        var winner = winnerGymId == first.GymId ? first : second;
        var criterion = byTotal ? "за сумарним XP" : "за середнім XP";
        return $"Перемагає «{winner.GymName}» {criterion}: {scores}.";
    }

    private static List<OpponentOptionDto> BuildOpponentOptions(IReadOnlyList<User> users, int userId)
    {
        return users
            .Where(u => u.Id != userId && IsFair(u))
            .Select(u => new OpponentOptionDto((int)u.Id, u.Username, ReadXp(u.UserProgress)))
            .OrderByDescending(o => o.Xp)
            .ThenBy(o => o.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<AthleteComparisonCardDto> BuildCardAsync(
        User user,
        IReadOnlyList<Gym> gyms,
        IReadOnlyList<Division> divisions,
        CancellationToken ct)
    {
        var progress = await _progress.GetByUserIdAsync((int)user.Id, ct);
        var xp = ReadXp(progress);

        return new AthleteComparisonCardDto(
            (int)user.Id,
            user.Username,
            gyms.FirstOrDefault(g => g.Id == user.GymId)?.Name ?? NoValue,
            divisions.FirstOrDefault(d => d.Id == user.DivisionId)?.Name ?? NoValue,
            xp,
            ReadLevel(progress, xp));
    }

    private OperationResult<T> Reject<T>(OperationResult<T> result)
    {
        _logger.LogWarning(
            "Head-to-head request rejected: error {ErrorCode}, field {Field}",
            result.ErrorCode,
            result.Field);

        return result;
    }

    private sealed record ComparisonSummary(
        long XpDifference,
        int LevelDifference,
        string AdvantageText,
        string StatusText,
        int? WinnerUserId);
}
