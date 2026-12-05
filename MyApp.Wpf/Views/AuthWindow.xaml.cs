using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views;

public partial class AuthWindow : Window
{
    private readonly AuthWindowViewModel _viewModel;
    private readonly IServiceProvider _services;

    public AuthWindow(AuthWindowViewModel viewModel, IServiceProvider services)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _services = services;
        DataContext = _viewModel;

        _viewModel.Login.LoginSucceeded += OnAuthenticated;
        _viewModel.Register.RegistrationSucceeded += OnAuthenticated;
    }

    private void OnLoginPasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.Login.Password = LoginPasswordInput.Password;
    }

    private void OnRegisterPasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.Register.Password = RegisterPasswordInput.Password;
    }

    private void OnRegisterConfirmPasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.Register.ConfirmPassword = RegisterConfirmPasswordInput.Password;
    }

    private void OnFillDemoClick(object sender, RoutedEventArgs e)
    {
        _viewModel.Login.Email = "athlete@gym.com";
        LoginPasswordInput.Password = "123456";
        _viewModel.Login.Password = "123456";
    }

    private void OnAuthenticated(object? sender, EventArgs e)
    {
        var mainWindow = _services.GetRequiredService<MainWindow>();
        System.Windows.Application.Current.MainWindow = mainWindow;
        mainWindow.Show();
        Close();
    }
}
