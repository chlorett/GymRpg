using MyApp.Domain.Enums;

namespace MyApp.Application.Dtos;

public sealed record CreateStaffAccountRequest(
    int AdminUserId,
    string Email,
    string Username,
    string Password,
    string ConfirmPassword,
    UserRole TargetRole);
