using MyApp.Application.Dtos;
using MyApp.Domain.Entities;
using MyApp.Domain.Enums;

namespace MyApp.Application.Interfaces;

public interface IWorkoutSessionService
{
    Task<IReadOnlyList<WorkoutSessionItemDto>> GetUserSessionsAsync(
        int userId,
        SessionStatus? statusFilter,
        CancellationToken cancellationToken = default);

    Task<OperationResult> ScheduleSessionFromTemplateAsync(
        ScheduleWorkoutSessionRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateSessionStatusAsync(
        UpdateSessionStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<SessionExecutionPlanDto>> GetSessionExecutionPlanAsync(
        int userId,
        int sessionId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<SessionExecutionSummaryDto>> CompleteSessionWithRecordsAsync(
        CompleteSessionExecutionRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<MicrocycleGenerationResultDto>> GenerateMicrocycleSessionsAsync(
        GenerateMicrocycleRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<MicrocycleOverviewDto>> GetMicrocycleTemplatesOverviewAsync(
    int userId,
    CancellationToken cancellationToken = default);

    /// <summary>
    /// Шаблони беруться за власником шаблонів (тренером), а сесії — за користувачем.
    /// </summary>
    Task<OperationResult<MicrocycleOverviewDto>> GetMicrocycleTemplatesOverviewAsync(
        int userId,
        int templatesOwnerUserId,
        CancellationToken cancellationToken = default);
}