using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MyApp.Application.Dtos;
using MyApp.Application.Interfaces;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class DeleteAccountViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly CurrentUserSession _userSession;
    private readonly ILogger<DeleteAccountViewModel> _logger;

    [ObservableProperty]
    private string _currentPassword = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private bool _isBusy;

    public DeleteAccountViewModel(
        IAuthService authService,
        CurrentUserSession userSession,
        ILogger<DeleteAccountViewModel> logger)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public event EventHandler? AccountDeleted;

    public string AccountInfoText => $"Акаунт: {_userSession.UserName} (ID: {_userSession.UserId})";

    private bool CanDelete() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            var result = await _authService.DeleteOwnAccountAsync(
                new DeleteOwnAccountRequest(_userSession.UserId, CurrentPassword));

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message ?? "Не вдалося видалити акаунт.";
                return;
            }

            _logger.LogInformation("Акаунт {UserId} успішно видалено з WPF", _userSession.UserId);
            AccountDeleted?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка видалення акаунта {UserId}", _userSession.UserId);
            ErrorMessage = "Не вдалося видалити акаунт. Спробуйте пізніше.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
