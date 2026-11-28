namespace MyApp.Application.Dtos;

public sealed record MicrocycleGenerationResultDto(
    int TemplateId,
    int SessionsCreated,
    IReadOnlyList<DateTime> ScheduledDates);