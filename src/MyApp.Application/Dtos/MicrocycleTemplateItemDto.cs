namespace MyApp.Application.Dtos;

public sealed record MicrocycleTemplateItemDto(
    int TemplateId,
    string Name,
    int ExercisesCount,
    int TotalSetsCount,
    IReadOnlyList<TemplateExerciseItemDto> Exercises);