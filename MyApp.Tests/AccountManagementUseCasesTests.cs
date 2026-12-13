using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Application.Services;
using MyApp.Domain.Entities;
using MyApp.Domain.Enums;

namespace MyApp.Tests;

public sealed class AccountManagementUseCasesTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly AuthService _service;

    public AccountManagementUseCasesTests()
    {
        _service = new AuthService(
            _users.Object,
            _hasher.Object,
            TimeProvider.System,
            NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task DeleteOwnAccountAsync_ValidPassword_DeletesUserAndReturnsSuccess()
    {
        var user = new User { Id = 10, Username = "athlete1", PasswordHash = "hashed" };
        _users.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("secret123", "hashed")).Returns(true);
        _users.Setup(r => r.DeleteAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.DeleteOwnAccountAsync(new DeleteOwnAccountRequest(10, "secret123"));

        Assert.True(result.IsSuccess);
        _users.Verify(r => r.DeleteAsync(10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteOwnAccountAsync_WrongPassword_ReturnsInvalidCredentials()
    {
        var user = new User { Id = 10, Username = "athlete1", PasswordHash = "hashed" };
        _users.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("wrong", "hashed")).Returns(false);

        var result = await _service.DeleteOwnAccountAsync(new DeleteOwnAccountRequest(10, "wrong"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.InvalidCredentials, result.ErrorCode);
        _users.Verify(r => r.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateStaffAccountAsync_ByAdmin_CreatesTrainerAccount()
    {
        var admin = new User { Id = 1, Username = "admin", Role = UserRole.Admin };
        _users.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
        _users.Setup(r => r.GetByEmailAsync("newcoach@gym.com", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _users.Setup(r => r.GetByUsernameAsync("coach_oleg", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _hasher.Setup(h => h.Hash("pass1234")).Returns("hashed_pass");

        User? created = null;
        _users.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => created = u)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateStaffAccountAsync(new CreateStaffAccountRequest(
            1,
            "newcoach@gym.com",
            "coach_oleg",
            "pass1234",
            "pass1234",
            UserRole.Trainer));

        Assert.True(result.IsSuccess);
        Assert.NotNull(created);
        Assert.Equal(UserRole.Trainer, created!.Role);
        Assert.Equal("newcoach@gym.com", created.Email);
        Assert.Equal("coach_oleg", created.Username);
    }

    [Fact]
    public async Task CreateStaffAccountAsync_ByNonAdmin_ReturnsAdminAccessRequired()
    {
        var regularUser = new User { Id = 5, Username = "athlete", Role = UserRole.User };
        _users.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(regularUser);

        var result = await _service.CreateStaffAccountAsync(new CreateStaffAccountRequest(
            5,
            "newcoach@gym.com",
            "coach_oleg",
            "pass1234",
            "pass1234",
            UserRole.Trainer));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.AdminAccessRequired, result.ErrorCode);
        _users.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateStaffAccountAsync_TargetRoleUser_ReturnsValidationFailed()
    {
        var result = await _service.CreateStaffAccountAsync(new CreateStaffAccountRequest(
            1,
            "newuser@gym.com",
            "just_user",
            "pass1234",
            "pass1234",
            UserRole.User));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.ErrorCode);
    }
}
