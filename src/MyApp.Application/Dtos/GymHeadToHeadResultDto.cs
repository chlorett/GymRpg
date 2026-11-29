namespace MyApp.Application.Dtos;

public sealed record GymHeadToHeadResultDto(
    GymDuelSideDto First,
    GymDuelSideDto Second,
    long TotalXpDifference,
    long AverageXpDifference,
    int? TotalWinnerGymId,
    int? AverageWinnerGymId,
    int? WinnerGymId,
    string SummaryText);
