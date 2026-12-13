using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views;

public partial class DeleteAccountWindow : Window
{
    private readonly DeleteAccountViewModel _viewModel;
    private readonly IServiceProvider _services;

    public DeleteAccountWindow(DeleteAccountViewModel viewModel, IServiceProvider services)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _services = services;
        DataContext = _viewModel;
        _viewModel.AccountDeleted += OnAccountDeleted;
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.CurrentPassword = PasswordInput.Password;
    }

    private async void OnConfirmDeleteClick(object sender, RoutedEventArgs e)
    {
        var confirmation = MessageBox.Show(
            this,
            "Ви впевнені, що хочете назавжди видалити свій акаунт?",
            "Підтвердження видалення — PulseForge",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation == MessageBoxResult.Yes)
        {
            await _viewModel.DeleteCommand.ExecuteAsync(null);
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnAccountDeleted(object? sender, EventArgs e)
    {
        MessageBox.Show(
            this,
            "Ваш акаунт успішно видалено. Сесію завершено.",
            "PulseForge",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        var previousMain = System.Windows.Application.Current.MainWindow;
        var authWindow = _services.GetRequiredService<AuthWindow>();
        System.Windows.Application.Current.MainWindow = authWindow;
        authWindow.Show();

        if (previousMain is not null && !ReferenceEquals(previousMain, authWindow))
        {
            previousMain.Close();
        }

        Close();
    }
}
