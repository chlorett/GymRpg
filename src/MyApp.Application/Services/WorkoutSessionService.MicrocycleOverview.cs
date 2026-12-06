using MyApp.Application.Dtos;
using MyApp.Domain.Entities;
using MyApp.Domain.Enums;

namespace MyApp.Application.Services;

public sealed partial class WorkoutSessionService
{
    private const int UpcomingSessionsLimit = 5;

    public Task<OperationResult<MicrocycleOverviewDto>> GetMicrocycleTemplatesOverviewAsync(
        int userId,
        CancellationToken cancellationToken = default) =>
        GetMicrocycleTemplatesOverviewAsync(userId, userId, cancellationToken);

    public async Task<OperationResult<MicrocycleOverviewDto>> GetMicrocycleTemplatesOverviewAsync(
        int userId,
        int templatesOwnerUserId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0 || templatesOwnerUserId <= 0)
        {
            return Fail<MicrocycleOverviewDto>(
                ErrorCodes.UserNotFound, nameof(userId), "Невідомий користувач.");
        }

        var templates = await _templateRepository.GetByUserIdAsync(templatesOwnerUserId, cancellationToken);
        var sessions = await _sessionRepository.GetSessionsByUserIdAsync(userId, cancellationToken);

        var templateItems = templates
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToMicrocycleTemplateDto)
            .ToList();

        DateTime today = _timeProvider.GetLocalNow().Date;
        var upcoming = sessions
            .Where(s => s.Status == SessionStatus.Planned && s.ScheduledDate.Date >= today)
            .OrderBy(s => s.ScheduledDate)
            .Take(UpcomingSessionsLimit)
            .Select(ToDto)
            .ToList();

        return OperationResult.Success(new MicrocycleOverviewDto(templateItems, upcoming));
    }

    private static MicrocycleTemplateItemDto ToMicrocycleTemplateDto(WorkoutTemplate template)
    {
        var items = template.WorkoutTemplateExercises ?? Array.Empty<WorkoutTemplateExercise>();

        var exercises = items
            .OrderBy(e => e.Position)
            .Select(e => new TemplateExerciseItemDto(
                Position: e.Position,
                ExerciseId: e.ExerciseId,
                ExerciseName: e.Exercise?.Name ?? $"Вправа #{e.ExerciseId}",
                EquipmentTypeText: WorkoutTemplateService.GetEquipmentTypeLabel(e.Exercise?.EquipmentType),
                TargetSets: e.TargetSets,
                TargetReps: e.TargetReps,
                SchemeText: $"{e.TargetSets} × {e.TargetReps}"))
            .ToList();

        return new MicrocycleTemplateItemDto(
            (int)template.Id,
            template.Name,
            exercises.Count,
            exercises.Sum(e => e.TargetSets),
            exercises);
    }
}