using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MyApp.Wpf.ViewModels;

public sealed partial class AuthWindowViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoginMode))]
    [NotifyPropertyChangedFor(nameof(IsRegisterMode))]
    private bool _isRegisterSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRegisterStep1))]
    [NotifyPropertyChangedFor(nameof(IsRegisterStep2))]
    private int _registerStep = 1;

    [ObservableProperty]
    private string? _step1ErrorMessage;

    public AuthWindowViewModel(LoginViewModel login, RegisterViewModel register)
    {
        Login = login ?? throw new ArgumentNullException(nameof(login));
        Register = register ?? throw new ArgumentNullException(nameof(register));
    }

    public LoginViewModel Login { get; }

    public RegisterViewModel Register { get; }

    public bool IsLoginMode => !IsRegisterSelected;

    public bool IsRegisterMode => IsRegisterSelected;

    public bool IsRegisterStep1 => RegisterStep == 1;

    public bool IsRegisterStep2 => RegisterStep == 2;

    [RelayCommand]
    private void SelectLoginMode()
    {
        IsRegisterSelected = false;
        Step1ErrorMessage = null;
    }

    [RelayCommand]
    private void SelectRegisterMode()
    {
        IsRegisterSelected = true;
        RegisterStep = 1;
        Step1ErrorMessage = null;
    }

    [RelayCommand]
    private void NextRegisterStep()
    {
        Step1ErrorMessage = null;
        Register.ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(Register.Email) || !Register.Email.Contains('@'))
        {
            Step1ErrorMessage = "Введіть коректний Email.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Register.Username) || Register.Username.Trim().Length < 3)
        {
            Step1ErrorMessage = "Ім'я користувача має містити щонайменше 3 символи.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Register.Password) || Register.Password.Length < 6)
        {
            Step1ErrorMessage = "Пароль має містити щонайменше 6 символів.";
            return;
        }

        if (!string.Equals(Register.Password, Register.ConfirmPassword, StringComparison.Ordinal))
        {
            Step1ErrorMessage = "Паролі не збігаються.";
            return;
        }

        RegisterStep = 2;
    }

    [RelayCommand]
    private void PreviousRegisterStep()
    {
        Register.ErrorMessage = null;
        RegisterStep = 1;
    }
}
