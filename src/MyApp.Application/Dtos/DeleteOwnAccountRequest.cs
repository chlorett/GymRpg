namespace MyApp.Application.Dtos;

public sealed record DeleteOwnAccountRequest(int UserId, string CurrentPassword);
