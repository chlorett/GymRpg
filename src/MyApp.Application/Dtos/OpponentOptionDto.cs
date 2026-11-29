namespace MyApp.Application.Dtos;

public sealed record OpponentOptionDto(int UserId, string Username, long Xp)
{
    public string DisplayText => $"{Username} · {Xp} XP";
}
