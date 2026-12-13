using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views.Tabs;

public partial class ProfileRecoveryTabView : UserControl
{
    private readonly IServiceProvider _services;
    private readonly ProfileRecoveryTabViewModel _viewModel;

    public ProfileRecoveryTabView(IServiceProvider services, ProfileRecoveryTabViewModel viewModel)
    {
        InitializeComponent();
        _services = services;
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
    }

    private void OnChangePasswordClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<ChangePasswordWindow>().Show();

    private void OnAffiliationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<AccountAffiliationWindow>().Show();

    private void OnMuscleLoadClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MuscleLoadWindow>().Show();

    private void OnGymModerationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymModerationWindow>().Show();

    private void OnCreateStaffAccountClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<CreateStaffAccountWindow>().Show();

    private void OnDeleteAccountClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<DeleteAccountWindow>().Show();
}
