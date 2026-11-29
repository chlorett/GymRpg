namespace MyApp.Application.Dtos;

public sealed record AthleteComparisonOverviewDto(
    AthleteComparisonCardDto Athlete,
    AthleteComparisonCardDto? Opponent,
    long XpDifference,
    int LevelDifference,
    string AdvantageText,
    string StatusText,
    int? WinnerUserId,
    IReadOnlyList<OpponentOptionDto> Opponents,
    IReadOnlyList<GymDto> Gyms);
