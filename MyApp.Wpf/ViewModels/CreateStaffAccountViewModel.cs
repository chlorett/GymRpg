using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Domain.Enums;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class CreateStaffAccountViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<CreateStaffAccountViewModel> _logger;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private string _selectedRoleLabel = "Тренер";

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _successMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateAccountCommand))]
    private bool _isBusy;

    public CreateStaffAccountViewModel(
        IAuthService authService,
        CurrentUserSession userSession,
        ILogger<CreateStaffAccountViewModel> logger)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<string> RoleOptions { get; } = new[] { "Тренер", "Адміністратор" };

    private bool CanCreateAccount() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanCreateAccount))]
    private async Task CreateAccountAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;
        IsBusy = true;

        try
        {
            var targetRole = string.Equals(SelectedRoleLabel, "Адміністратор", StringComparison.Ordinal)
                ? UserRole.Admin
                : UserRole.Trainer;

            var request = new CreateStaffAccountRequest(
                _userSession.UserId,
                Email,
                Username,
                Password,
                ConfirmPassword,
                targetRole);

            var result = await _authService.CreateStaffAccountAsync(request);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message ?? "Не вдалося створити службовий акаунт.";
                return;
            }

            SuccessMessage = $"Акаунт «{Username.Trim()}» із роллю «{SelectedRoleLabel}» успішно створено!";
            Email = string.Empty;
            Username = string.Empty;
            Password = string.Empty;
            ConfirmPassword = string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка створення службового акаунта");
            ErrorMessage = "Не вдалося створити акаунт. Спробуйте пізніше.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
