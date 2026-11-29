namespace MyApp.Application.Dtos;

public sealed record AthleteComparisonCardDto(
    int UserId,
    string Username,
    string GymName,
    string DivisionName,
    long Xp,
    int Level);
