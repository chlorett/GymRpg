using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Domain.Entities;
using MyApp.Domain.Enums;

namespace MyApp.Application.Services;

public sealed partial class WorkoutSessionService
{
    private const int MinCycleValue = 1;
    private const int MaxCycleValue = 7;

    public async Task<OperationResult<MicrocycleGenerationResultDto>> GenerateMicrocycleSessionsAsync(
        GenerateMicrocycleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return Fail<MicrocycleGenerationResultDto>(
                ErrorCodes.ValidationFailed, nameof(request), "Запит не може бути порожнім.");
        }

        if (request.UserId <= 0)
        {
            return Fail<MicrocycleGenerationResultDto>(
                ErrorCodes.UserNotFound, nameof(request.UserId), "Невідомий користувач.");
        }

        if (request.SessionsCount is < MinCycleValue or > MaxCycleValue)
        {
            return Fail<MicrocycleGenerationResultDto>(
                ErrorCodes.ValidationFailed,
                nameof(request.SessionsCount),
                $"Кількість сесій має бути від {MinCycleValue} до {MaxCycleValue}.");
        }

        if (request.IntervalDays is < MinCycleValue or > MaxCycleValue)
        {
            return Fail<MicrocycleGenerationResultDto>(
                ErrorCodes.ValidationFailed,
                nameof(request.IntervalDays),
                $"Інтервал має бути від {MinCycleValue} до {MaxCycleValue} днів.");
        }

        DateTime today = _timeProvider.GetLocalNow().Date;
        if (request.StartDate.Date < today)
        {
            return Fail<MicrocycleGenerationResultDto>(
                ErrorCodes.ValidationFailed,
                nameof(request.StartDate),
                "Дата старту мікроциклу не може бути в минулому.");
        }

        var template = await _templateRepository.GetByIdWithExercisesAsync(request.TemplateId, cancellationToken);
        if (template is null)
        {
            return Fail<MicrocycleGenerationResultDto>(
                ErrorCodes.TemplateNotFound, nameof(request.TemplateId), "Шаблон тренування не знайдено.");
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        var items = new List<(Workout Workout, WorkoutSession Session)>();
        var dates = new List<DateTime>();

        for (int i = 0; i < request.SessionsCount; i++)
        {
            DateTime date = request.StartDate.Date.AddDays(i * request.IntervalDays);

            string name = $"{template.Name} #{i + 1}";
            if (name.Length > MaxNameLength)
            {
                name = name[..MaxNameLength];
            }

            var workout = new Workout
            {
                UserId = request.UserId,
                Name = name,
                BasedOnTemplateId = template.Id,
                CreatedAt = now,
                UpdatedAt = now,
            };

            foreach (var exercise in template.WorkoutTemplateExercises.OrderBy(e => e.Position))
            {
                workout.WorkoutExercises.Add(new WorkoutExercise
                {
                    ExerciseId = exercise.ExerciseId,
                    Position = exercise.Position,
                    TargetSets = exercise.TargetSets,
                    TargetReps = exercise.TargetReps,
                });
            }

            var session = new WorkoutSession
            {
                ScheduledDate = DateTime.SpecifyKind(date, DateTimeKind.Utc),
                Status = SessionStatus.Planned,
                CreatedAt = now,
            };

            items.Add((workout, session));
            dates.Add(date);
        }

        await _sessionRepository.AddWorkoutsWithSessionsAsync(items, cancellationToken);

        return OperationResult.Success(
            new MicrocycleGenerationResultDto((int)template.Id, items.Count, dates));
    }

    private OperationResult<T> Fail<T>(string errorCode, string field, string message)
    {
        _logger.LogWarning(
            "Відмова валідації мікроциклу: [{ErrorCode}] Field={Field} Message={Message}",
            errorCode,
            field,
            message);

        return OperationResult.Fail<T>(errorCode, field, message);
    }
}