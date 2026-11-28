using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Moq;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Application.Rules;
using MyApp.Application.Services;
using MyApp.Domain.Entities;
using MyApp.Domain.Enums;
using Xunit;

namespace MyApp.Tests;

public sealed class WorkoutTemplateServiceSchemeTests
{
    private const int TrainerId = 1;
    private const int TemplateId = 5;
    private const int ExerciseId = 10;

    private readonly Mock<IWorkoutTemplateRepository> _templates = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IExerciseRepository> _exercises = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 8, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeLogger<WorkoutTemplateService> _logger = new();

    [Fact]
    public async Task UpdateScheme_ValidRequest_SavesNewSchemeAndReturnsDetails()
    {
        var template = CreateTemplate(ownerId: TrainerId);
        SetupTemplate(template);
        _templates
            .Setup(r => r.UpdateExerciseSchemeAsync(
                TemplateId,
                ExerciseId,
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .Callback<int, int, int, int, CancellationToken>((_, exerciseId, sets, reps, _) =>
            {
                var item = template.WorkoutTemplateExercises.First(e => e.ExerciseId == exerciseId);
                item.TargetSets = (short)sets;
                item.TargetReps = (short)reps;
            })
            .Returns(Task.CompletedTask);
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, 4, 8));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(TemplateId, result.Value.TemplateId);
        Assert.Equal(4, result.Value.Exercises[0].TargetSets);
        Assert.Equal(8, result.Value.Exercises[0].TargetReps);
        Assert.Equal("4 × 8", result.Value.Exercises[0].SchemeText);

        _templates.Verify(
            r => r.UpdateExerciseSchemeAsync(TemplateId, ExerciseId, 4, 8, It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.DoesNotContain(_logger.Collector.GetSnapshot(), r => r.Level == LogLevel.Warning);
    }

    [Theory]
    [InlineData(TemplateRules.MinTargetSets, WorkoutRules.MinReps)]
    [InlineData(WorkoutRules.MaxSets, WorkoutRules.MaxReps)]
    public async Task UpdateScheme_BoundaryValues_AreAccepted(int sets, int reps)
    {
        SetupTemplate(CreateTemplate(ownerId: TrainerId));
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, sets, reps));

        Assert.True(result.IsSuccess);
        _templates.Verify(
            r => r.UpdateExerciseSchemeAsync(TemplateId, ExerciseId, sets, reps, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateScheme_NullRequest_ReturnsValidationFailed()
    {
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(null!);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        VerifyNotUpdated();
    }

    [Theory]
    [InlineData(0, TemplateId, ExerciseId)]
    [InlineData(TrainerId, 0, ExerciseId)]
    [InlineData(TrainerId, TemplateId, 0)]
    [InlineData(-1, -1, -1)]
    public async Task UpdateScheme_InvalidIds_ReturnsValidationFailed(int userId, int templateId, int exerciseId)
    {
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(userId, templateId, exerciseId, 4, 8));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        VerifyNotUpdated();
    }

    [Theory]
    [InlineData(TemplateRules.MinTargetSets - 1)]
    [InlineData(-5)]
    [InlineData(WorkoutRules.MaxSets + 1)]
    public async Task UpdateScheme_TargetSetsOutOfRange_ReturnsValidationFailedOnTargetSets(int sets)
    {
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, sets, 8));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(nameof(UpdateTemplateSchemeRequest.TargetSets), result.Field);
        VerifyNotUpdated();
    }

    [Theory]
    [InlineData(WorkoutRules.MinReps - 1)]
    [InlineData(-5)]
    [InlineData(WorkoutRules.MaxReps + 1)]
    public async Task UpdateScheme_TargetRepsOutOfRange_ReturnsValidationFailedOnTargetReps(int reps)
    {
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, 4, reps));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(nameof(UpdateTemplateSchemeRequest.TargetReps), result.Field);
        VerifyNotUpdated();
    }

    [Fact]
    public async Task UpdateScheme_TemplateNotFound_ReturnsTemplateNotFound()
    {
        _templates
            .Setup(r => r.GetByIdWithExercisesAsync(TemplateId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkoutTemplate?)null);
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, 4, 8));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.TemplateNotFound, result.ErrorCode);
        VerifyNotUpdated();
    }

    [Fact]
    public async Task UpdateScheme_ForeignTemplate_ReturnsTemplateAccessDenied()
    {
        SetupTemplate(CreateTemplate(ownerId: 99));
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, 4, 8));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.TemplateAccessDenied, result.ErrorCode);
        VerifyNotUpdated();
    }

    [Fact]
    public async Task UpdateScheme_ExerciseNotInTemplate_ReturnsExerciseNotFound()
    {
        SetupTemplate(CreateTemplate(ownerId: TrainerId));
        var service = CreateService();

        var result = await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, 777, 4, 8));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ExerciseNotFound, result.ErrorCode);
        Assert.Equal(nameof(UpdateTemplateSchemeRequest.ExerciseId), result.Field);
        VerifyNotUpdated();
    }

    [Fact]
    public async Task UpdateScheme_Rejected_LogsWarning()
    {
        SetupTemplate(CreateTemplate(ownerId: 99));
        var service = CreateService();

        await service.UpdateTemplateExerciseSchemeAsync(
            new UpdateTemplateSchemeRequest(TrainerId, TemplateId, ExerciseId, 4, 8));

        Assert.Equal(LogLevel.Warning, _logger.LatestRecord.Level);
    }

    private static WorkoutTemplate CreateTemplate(int ownerId) =>
        new()
        {
            Id = TemplateId,
            TrainerId = ownerId,
            Name = "Верх тіла",
            WorkoutTemplateExercises = new List<WorkoutTemplateExercise>
            {
                new()
                {
                    ExerciseId = ExerciseId,
                    Position = 1,
                    TargetSets = 3,
                    TargetReps = 10,
                    Exercise = new Exercise { Id = ExerciseId, Name = "Жим лежачи", EquipmentType = EquipmentType.Gym },
                },
            },
        };

    private WorkoutTemplateService CreateService() =>
        new(_templates.Object, _users.Object, _exercises.Object, _time, _logger);

    private void SetupTemplate(WorkoutTemplate template) =>
        _templates
            .Setup(r => r.GetByIdWithExercisesAsync(TemplateId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(template);

    private void VerifyNotUpdated() =>
        _templates.Verify(
            r => r.UpdateExerciseSchemeAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
}