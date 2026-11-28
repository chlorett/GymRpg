using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Moq;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Application.Services;
using MyApp.Domain.Entities;
using MyApp.Domain.Enums;
using Xunit;

namespace MyApp.Tests;

public sealed class WorkoutSessionServiceMicrocycleTests
{
    private const int UserId = 7;
    private const int TemplateId = 3;

    private readonly Mock<IWorkoutSessionRepository> _sessions = new();
    private readonly Mock<IWorkoutTemplateRepository> _templates = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 8, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeLogger<WorkoutSessionService> _logger = new();

    [Fact]
    public async Task Generate_ValidRequest_SavesPlannedSessionsWithStepOfInterval()
    {
        SetupTemplate();
        var saved = CaptureSavedItems();
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), 3, 2);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(3, result.Value.SessionsCreated);
        Assert.Equal(
            new[] { Day(10), Day(12), Day(14) },
            result.Value.ScheduledDates);

        var items = saved.Items;
        Assert.NotNull(items);
        Assert.Equal(3, items.Count);
        Assert.All(items, item => Assert.Equal(SessionStatus.Planned, item.Session.Status));
        Assert.All(items, item => Assert.Equal(DateTimeKind.Utc, item.Session.ScheduledDate.Kind));
        Assert.Equal(Day(12), items[1].Session.ScheduledDate.Date);
    }

    [Fact]
    public async Task Generate_ValidRequest_CopiesTemplateExercisesIntoEachWorkout()
    {
        SetupTemplate();
        var saved = CaptureSavedItems();
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), 2, 1);

        await service.GenerateMicrocycleSessionsAsync(request);

        var items = saved.Items;
        Assert.NotNull(items);
        Assert.Equal("Ноги #1", items[0].Workout.Name);
        Assert.Equal("Ноги #2", items[1].Workout.Name);

        foreach (var (workout, _) in items)
        {
            Assert.Equal(UserId, workout.UserId);
            Assert.Equal(TemplateId, workout.BasedOnTemplateId);
            Assert.Equal(2, workout.WorkoutExercises.Count);

            var first = workout.WorkoutExercises.First();
            Assert.Equal(101, first.ExerciseId);
            Assert.Equal(1, first.Position);
            Assert.Equal(4, first.TargetSets);
            Assert.Equal(8, first.TargetReps);
        }
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(7, 7)]
    public async Task Generate_BoundaryValues_AreAccepted(int sessionsCount, int intervalDays)
    {
        SetupTemplate();
        var saved = CaptureSavedItems();
        var service = CreateService();
        var start = Day(10);
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, start, sessionsCount, intervalDays);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(sessionsCount, result.Value.SessionsCreated);
        Assert.Equal(start.AddDays((sessionsCount - 1) * intervalDays), result.Value.ScheduledDates[^1]);
        Assert.NotNull(saved.Items);
    }

    [Fact]
    public async Task Generate_StartDateIsToday_IsAccepted()
    {
        SetupTemplate();
        CaptureSavedItems();
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, _time.GetLocalNow().Date, 2, 2);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Generate_NullRequest_ReturnsValidationFailed()
    {
        var service = CreateService();

        var result = await service.GenerateMicrocycleSessionsAsync(null!);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        VerifyNothingSaved();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Generate_InvalidUserId_ReturnsUserNotFound(int userId)
    {
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(userId, TemplateId, Day(10), 3, 2);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.UserNotFound, result.ErrorCode);
        VerifyNothingSaved();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(8)]
    public async Task Generate_SessionsCountOutOfRange_ReturnsValidationFailedOnSessionsCount(int sessionsCount)
    {
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), sessionsCount, 2);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(nameof(GenerateMicrocycleRequest.SessionsCount), result.Field);
        VerifyNothingSaved();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(8)]
    public async Task Generate_IntervalDaysOutOfRange_ReturnsValidationFailedOnIntervalDays(int intervalDays)
    {
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), 3, intervalDays);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(nameof(GenerateMicrocycleRequest.IntervalDays), result.Field);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Generate_StartDateInThePast_ReturnsValidationFailedOnStartDate()
    {
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(
            UserId,
            TemplateId,
            _time.GetLocalNow().Date.AddDays(-1),
            3,
            2);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(nameof(GenerateMicrocycleRequest.StartDate), result.Field);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Generate_TemplateNotFound_ReturnsTemplateNotFound()
    {
        _templates
            .Setup(r => r.GetByIdWithExercisesAsync(TemplateId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkoutTemplate?)null);
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), 3, 2);

        var result = await service.GenerateMicrocycleSessionsAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.TemplateNotFound, result.ErrorCode);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Generate_ValidationFailure_LogsWarning()
    {
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), 0, 2);

        await service.GenerateMicrocycleSessionsAsync(request);

        Assert.Equal(LogLevel.Warning, _logger.LatestRecord.Level);
    }

    [Fact]
    public async Task Generate_ValidRequest_DoesNotLogWarnings()
    {
        SetupTemplate();
        CaptureSavedItems();
        var service = CreateService();
        var request = new GenerateMicrocycleRequest(UserId, TemplateId, Day(10), 3, 2);

        await service.GenerateMicrocycleSessionsAsync(request);

        Assert.DoesNotContain(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Warning);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Overview_InvalidUserId_ReturnsUserNotFoundAndLogsWarning(int userId)
    {
        var service = CreateService();

        var result = await service.GetMicrocycleTemplatesOverviewAsync(userId);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.UserNotFound, result.ErrorCode);
        Assert.Equal(LogLevel.Warning, _logger.LatestRecord.Level);
    }

    [Fact]
    public async Task Overview_ReturnsTemplatesAndOnlyUpcomingPlannedSessions()
    {
        _templates
            .Setup(r => r.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<WorkoutTemplate> { CreateTemplate() });
        _sessions
            .Setup(r => r.GetSessionsByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<WorkoutSession>
            {
                CreateSession(1, SessionStatus.Planned, Day(1)),
                CreateSession(2, SessionStatus.Planned, Day(12)),
                CreateSession(3, SessionStatus.Planned, Day(10)),
                CreateSession(4, SessionStatus.Completed, Day(11)),
            });
        var service = CreateService();

        var result = await service.GetMicrocycleTemplatesOverviewAsync(UserId);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        var template = Assert.Single(result.Value.Templates);
        Assert.Equal("Ноги", template.Name);
        Assert.Equal(2, template.ExercisesCount);
        Assert.Equal(7, template.TotalSetsCount);
        Assert.Equal("Присідання", template.Exercises[0].ExerciseName);
        Assert.Equal("4 × 8", template.Exercises[0].SchemeText);

        Assert.Equal(2, result.Value.UpcomingSessions.Count);
        Assert.Equal(Day(10), result.Value.UpcomingSessions[0].ScheduledDate);
        Assert.Equal(Day(12), result.Value.UpcomingSessions[1].ScheduledDate);
    }

    private static DateTime Day(int day) =>
        new(2026, 11, day, 0, 0, 0, DateTimeKind.Utc);

    private static WorkoutSession CreateSession(long id, SessionStatus status, DateTime date) =>
        new()
        {
            Id = id,
            WorkoutId = id,
            Status = status,
            ScheduledDate = DateTime.SpecifyKind(date, DateTimeKind.Utc),
            Workout = new Workout { Id = id, UserId = UserId, Name = $"Тренування {id}" },
        };

    private static WorkoutTemplate CreateTemplate() =>
        new()
        {
            Id = TemplateId,
            Name = "Ноги",
            WorkoutTemplateExercises = new List<WorkoutTemplateExercise>
            {
                new()
                {
                    ExerciseId = 102,
                    Position = 2,
                    TargetSets = 3,
                    TargetReps = 12,
                    Exercise = new Exercise { Id = 102, Name = "Випади", EquipmentType = EquipmentType.Calisthenics },
                },
                new()
                {
                    ExerciseId = 101,
                    Position = 1,
                    TargetSets = 4,
                    TargetReps = 8,
                    Exercise = new Exercise { Id = 101, Name = "Присідання", EquipmentType = EquipmentType.Gym },
                },
            },
        };

    private WorkoutSessionService CreateService() =>
        new(_sessions.Object, _templates.Object, _time, _logger);

    private void SetupTemplate() =>
        _templates
            .Setup(r => r.GetByIdWithExercisesAsync(TemplateId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateTemplate());

    private SavedItems CaptureSavedItems()
    {
        var saved = new SavedItems();
        _sessions
            .Setup(r => r.AddWorkoutsWithSessionsAsync(
                It.IsAny<IReadOnlyList<(Workout Workout, WorkoutSession Session)>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<(Workout Workout, WorkoutSession Session)>, CancellationToken>(
                (items, _) => saved.Items = items)
            .Returns(Task.CompletedTask);
        return saved;
    }

    private void VerifyNothingSaved() =>
        _sessions.Verify(
            r => r.AddWorkoutsWithSessionsAsync(
                It.IsAny<IReadOnlyList<(Workout Workout, WorkoutSession Session)>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

    private sealed class SavedItems
    {
        public IReadOnlyList<(Workout Workout, WorkoutSession Session)>? Items { get; set; }
    }
}