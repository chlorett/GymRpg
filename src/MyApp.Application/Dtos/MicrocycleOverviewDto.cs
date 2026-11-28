namespace MyApp.Application.Dtos;

public sealed record MicrocycleOverviewDto(
    IReadOnlyList<MicrocycleTemplateItemDto> Templates,
    IReadOnlyList<WorkoutSessionItemDto> UpcomingSessions);