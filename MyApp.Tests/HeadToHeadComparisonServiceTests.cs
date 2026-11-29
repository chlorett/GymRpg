using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Application.Services;
using MyApp.Domain.Entities;
using Xunit;

namespace MyApp.Tests;

public sealed class HeadToHeadComparisonServiceTests
{
    private const int AthleteId = 1;
    private const int RivalId = 2;
    private const int BlockedId = 3;
    private const int ExcludedId = 4;
    private const int IronGymId = 10;
    private const int AlphaGymId = 11;
    private const int EmptyGymId = 12;

    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUserProgressRepository> _progress = new();
    private readonly FakeLogger<HeadToHeadComparisonService> _logger = new();
    private readonly HeadToHeadComparisonService _service;

    public HeadToHeadComparisonServiceTests()
    {
        _users
            .Setup(u => u.GetGymsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Gym>
            {
                new() { Id = IronGymId, RegionId = 1, Name = "Iron Temple" },
                new() { Id = AlphaGymId, RegionId = 1, Name = "Alpha Gym" },
            });
        _users
            .Setup(u => u.GetDivisionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Division>
            {
                new() { Id = 1, Name = "Новачок" },
                new() { Id = 2, Name = "Любитель" },
            });
        _users
            .Setup(u => u.GetGymClubStatsAsync(null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GymClubStatsDto>
            {
                new(IronGymId, "Iron Temple", 1, "Київ", 3, 6000, "hero"),
                new(AlphaGymId, "Alpha Gym", 1, "Київ", 2, 5000, "rival"),
                new(EmptyGymId, "Empty Hall", 1, "Київ", 0, 0, null),
            });

        AddUser(AthleteId, "hero", IronGymId, 2, 1500, 2);
        AddUser(RivalId, "rival", AlphaGymId, 1, 900, 1);
        AddUser(BlockedId, "cheater", null, 1, 5000, 6, isBlocked: true);
        AddUser(ExcludedId, "hidden", null, 1, 4000, 5, isExcluded: true);

        _progress
            .Setup(p => p.GetLeaderboardUsersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<User>
            {
                Build(AthleteId, "hero", IronGymId, 2, 1500, 2, false, false),
                Build(RivalId, "rival", AlphaGymId, 1, 900, 1, false, false),
                Build(BlockedId, "cheater", null, 1, 5000, 6, true, false),
                Build(ExcludedId, "hidden", null, 1, 4000, 5, false, true),
                Build(5, "zeta", null, 1, 900, 1, false, false),
                Build(6, "alpha", null, 1, 900, 1, false, false),
            });

        _service = new HeadToHeadComparisonService(_users.Object, _progress.Object, _logger);
    }

    [Fact]
    public async Task Overview_WithoutOpponent_ReturnsAthleteCardAndPrompt()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId);

        Assert.True(result.IsSuccess);
        var overview = result.Value!;
        Assert.Equal("hero", overview.Athlete.Username);
        Assert.Equal("Iron Temple", overview.Athlete.GymName);
        Assert.Equal("Любитель", overview.Athlete.DivisionName);
        Assert.Equal(1500, overview.Athlete.Xp);
        Assert.Null(overview.Opponent);
        Assert.Equal(0, overview.XpDifference);
        Assert.Null(overview.WinnerUserId);
        Assert.Equal("Оберіть суперника для порівняння.", overview.AdvantageText);
    }

    [Fact]
    public async Task Overview_AthleteAhead_ReportsPositiveDifferenceAndWin()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId, RivalId);

        Assert.True(result.IsSuccess);
        var overview = result.Value!;
        Assert.Equal(600, overview.XpDifference);
        Assert.Equal(1, overview.LevelDifference);
        Assert.Equal(AthleteId, overview.WinnerUserId);
        Assert.Equal("Ви попереду на 600 XP.", overview.AdvantageText);
        Assert.Equal("Ви перемагаєте у дуелі.", overview.StatusText);
        Assert.Equal("rival", overview.Opponent!.Username);
        Assert.Equal("Alpha Gym", overview.Opponent.GymName);
    }

    [Fact]
    public async Task Overview_OpponentAhead_ReportsNegativeDifferenceAndOpponentWin()
    {
        SetProgress(AthleteId, 400, 1);

        var result = await _service.GetComparisonOverviewAsync(AthleteId, RivalId);

        var overview = result.Value!;
        Assert.Equal(-500, overview.XpDifference);
        Assert.Equal(RivalId, overview.WinnerUserId);
        Assert.Equal("Суперник rival попереду на 500 XP.", overview.AdvantageText);
        Assert.Equal("У дуелі перемагає rival.", overview.StatusText);
    }

    [Fact]
    public async Task Overview_EqualXpAndLevel_IsDraw()
    {
        SetProgress(AthleteId, 900, 1);

        var result = await _service.GetComparisonOverviewAsync(AthleteId, RivalId);

        var overview = result.Value!;
        Assert.Equal(0, overview.XpDifference);
        Assert.Null(overview.WinnerUserId);
        Assert.Equal("XP порівну.", overview.AdvantageText);
        Assert.Equal("Нічия.", overview.StatusText);
    }

    [Fact]
    public async Task Overview_EqualXpButHigherLevel_WinsByLevel()
    {
        SetProgress(AthleteId, 900, 3);

        var result = await _service.GetComparisonOverviewAsync(AthleteId, RivalId);

        var overview = result.Value!;
        Assert.Equal(AthleteId, overview.WinnerUserId);
        Assert.Equal(2, overview.LevelDifference);
    }

    [Fact]
    public async Task Overview_MissingProgress_TreatsXpAsZeroAndLevelOne()
    {
        _progress
            .Setup(p => p.GetByUserIdAsync(RivalId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserProgress?)null);

        var result = await _service.GetComparisonOverviewAsync(AthleteId, RivalId);

        Assert.Equal(0, result.Value!.Opponent!.Xp);
        Assert.Equal(1, result.Value.Opponent.Level);
        Assert.Equal(1500, result.Value.XpDifference);
    }

    [Fact]
    public async Task Overview_UserWithoutGymOrDivision_ShowsPlaceholders()
    {
        AddUser(7, "newbie", null, null, 0, 1);

        var result = await _service.GetComparisonOverviewAsync(7);

        Assert.Equal("—", result.Value!.Athlete.GymName);
        Assert.Equal("—", result.Value.Athlete.DivisionName);
    }

    [Fact]
    public async Task Overview_Opponents_ExcludeSelfBlockedAndExcluded()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId);

        var names = result.Value!.Opponents.Select(o => o.Username).ToList();
        Assert.DoesNotContain("hero", names);
        Assert.DoesNotContain("cheater", names);
        Assert.DoesNotContain("hidden", names);
        Assert.Contains("rival", names);
    }

    [Fact]
    public async Task Overview_Opponents_AreSortedByXpThenName()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId);

        Assert.Equal(new[] { "alpha", "rival", "zeta" }, result.Value!.Opponents.Select(o => o.Username));
        Assert.Equal("alpha · 900 XP", result.Value.Opponents[0].DisplayText);
    }

    [Fact]
    public async Task Overview_Gyms_AreSortedByName()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId);

        Assert.Equal(new[] { "Alpha Gym", "Iron Temple" }, result.Value!.Gyms.Select(g => g.Name));
    }

    [Fact]
    public async Task Overview_Success_LogsInformationWithoutWarnings()
    {
        await _service.GetComparisonOverviewAsync(AthleteId, RivalId);

        Assert.Single(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Information);
        Assert.DoesNotContain(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Warning);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Overview_InvalidUserId_FailsValidation(int userId)
    {
        var result = await _service.GetComparisonOverviewAsync(userId);

        AssertFailure(result, ErrorCodes.ValidationFailed, "userId");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Overview_InvalidOpponentId_FailsValidation(int opponentId)
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId, opponentId);

        AssertFailure(result, ErrorCodes.ValidationFailed, "opponentUserId");
    }

    [Fact]
    public async Task Overview_OpponentIsSelf_FailsValidation()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId, AthleteId);

        AssertFailure(result, ErrorCodes.ValidationFailed, "opponentUserId");
        _users.Verify(u => u.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Overview_UserNotFound_Fails()
    {
        var result = await _service.GetComparisonOverviewAsync(99);

        AssertFailure(result, ErrorCodes.UserNotFound, "userId");
    }

    [Fact]
    public async Task Overview_OpponentNotFound_Fails()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId, 99);

        AssertFailure(result, ErrorCodes.UserNotFound, "opponentUserId");
    }

    [Fact]
    public async Task Overview_BlockedOpponent_IsDenied()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId, BlockedId);

        AssertFailure(result, ErrorCodes.ModerationAccessDenied, "opponentUserId");
    }

    [Fact]
    public async Task Overview_ExcludedOpponent_IsDenied()
    {
        var result = await _service.GetComparisonOverviewAsync(AthleteId, ExcludedId);

        AssertFailure(result, ErrorCodes.ModerationAccessDenied, "opponentUserId");
    }

    [Fact]
    public async Task Gyms_FirstLeadsByTotal_ReportsDifferencesAndWinner()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, AlphaGymId);

        Assert.True(result.IsSuccess);
        var duel = result.Value!;
        Assert.Equal(1000, duel.TotalXpDifference);
        Assert.Equal(-500, duel.AverageXpDifference);
        Assert.Equal(IronGymId, duel.TotalWinnerGymId);
        Assert.Equal(AlphaGymId, duel.AverageWinnerGymId);
        Assert.Equal(IronGymId, duel.WinnerGymId);
        Assert.Contains("Iron Temple", duel.SummaryText);
        Assert.Contains("сумарним", duel.SummaryText);
    }

    [Fact]
    public async Task Gyms_CalculatesAverageAndLeader()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, AlphaGymId);

        var duel = result.Value!;
        Assert.Equal(2000, duel.First.AverageXp);
        Assert.Equal(2500, duel.Second.AverageXp);
        Assert.Equal("hero", duel.First.LeaderNickname);
        Assert.Equal("Київ", duel.First.RegionName);
        Assert.Equal(3, duel.First.ActiveAthletes);
    }

    [Fact]
    public async Task Gyms_OrderOfArguments_SwapsSigns()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(AlphaGymId, IronGymId);

        Assert.Equal(-1000, result.Value!.TotalXpDifference);
        Assert.Equal(IronGymId, result.Value.WinnerGymId);
    }

    [Fact]
    public async Task Gyms_EqualTotals_DecidedByAverage()
    {
        SetClubStats(
            new GymClubStatsDto(IronGymId, "Iron Temple", 1, "Київ", 4, 6000, "hero"),
            new GymClubStatsDto(AlphaGymId, "Alpha Gym", 1, "Київ", 2, 6000, "rival"));

        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, AlphaGymId);

        var duel = result.Value!;
        Assert.Null(duel.TotalWinnerGymId);
        Assert.Equal(AlphaGymId, duel.AverageWinnerGymId);
        Assert.Equal(AlphaGymId, duel.WinnerGymId);
        Assert.Contains("середнім", duel.SummaryText);
    }

    [Fact]
    public async Task Gyms_EqualTotalsAndAverages_IsDraw()
    {
        SetClubStats(
            new GymClubStatsDto(IronGymId, "Iron Temple", 1, "Київ", 2, 4000, "hero"),
            new GymClubStatsDto(AlphaGymId, "Alpha Gym", 1, "Київ", 2, 4000, "rival"));

        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, AlphaGymId);

        Assert.Null(result.Value!.WinnerGymId);
        Assert.StartsWith("Нічия", result.Value.SummaryText);
    }

    [Fact]
    public async Task Gyms_EmptyGym_HasZeroAverageAndNoLeader()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, EmptyGymId);

        var empty = result.Value!.Second;
        Assert.Equal(0, empty.AverageXp);
        Assert.Equal("—", empty.LeaderNickname);
        Assert.Equal(IronGymId, result.Value.WinnerGymId);
    }

    [Fact]
    public async Task Gyms_Success_LogsInformationWithoutWarnings()
    {
        await _service.CompareGymsHeadToHeadAsync(IronGymId, AlphaGymId);

        Assert.Single(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Information);
        Assert.DoesNotContain(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task Gyms_SameGym_FailsValidationAndLogsWarning()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, IronGymId);

        AssertFailure(result, ErrorCodes.ValidationFailed, "secondGymId");
        _users.Verify(
            u => u.GetGymClubStatsAsync(It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(0, 11, "firstGymId")]
    [InlineData(-1, 11, "firstGymId")]
    [InlineData(10, 0, "secondGymId")]
    [InlineData(10, -3, "secondGymId")]
    public async Task Gyms_InvalidIds_FailValidation(int first, int second, string field)
    {
        var result = await _service.CompareGymsHeadToHeadAsync(first, second);

        AssertFailure(result, ErrorCodes.ValidationFailed, field);
    }

    [Fact]
    public async Task Gyms_UnknownFirstGym_FailsWithGymNotFound()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(99, AlphaGymId);

        AssertFailure(result, ErrorCodes.GymNotFound, "firstGymId");
    }

    [Fact]
    public async Task Gyms_UnknownSecondGym_FailsWithGymNotFound()
    {
        var result = await _service.CompareGymsHeadToHeadAsync(IronGymId, 99);

        AssertFailure(result, ErrorCodes.GymNotFound, "secondGymId");
    }

    [Fact]
    public void Constructor_NullDependencies_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new HeadToHeadComparisonService(null!, _progress.Object, _logger));
        Assert.Throws<ArgumentNullException>(() => new HeadToHeadComparisonService(_users.Object, null!, _logger));
        Assert.Throws<ArgumentNullException>(() => new HeadToHeadComparisonService(_users.Object, _progress.Object, null!));
    }

    private static User Build(
        long id,
        string name,
        int? gymId,
        int? divisionId,
        long xp,
        int level,
        bool isBlocked,
        bool isExcluded)
    {
        return new User
        {
            Id = id,
            Username = name,
            GymId = gymId,
            DivisionId = divisionId,
            IsBlocked = isBlocked,
            IsExcludedFromLeaderboard = isExcluded,
            UserProgress = new UserProgress { UserId = id, Xp = xp, Level = level },
        };
    }

    private void AssertFailure<T>(OperationResult<T> result, string errorCode, string field)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(errorCode, result.ErrorCode);
        Assert.Equal(field, result.Field);
        Assert.Single(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Warning);
    }

    private void AddUser(
        int id,
        string name,
        int? gymId,
        int? divisionId,
        long xp,
        int level,
        bool isBlocked = false,
        bool isExcluded = false)
    {
        _users
            .Setup(u => u.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Build(id, name, gymId, divisionId, xp, level, isBlocked, isExcluded));
        SetProgress(id, xp, level);
    }

    private void SetProgress(int userId, long xp, int level)
    {
        _progress
            .Setup(p => p.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProgress { UserId = userId, Xp = xp, Level = level });
    }

    private void SetClubStats(params GymClubStatsDto[] stats)
    {
        _users
            .Setup(u => u.GetGymClubStatsAsync(null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stats.ToList());
    }
}
