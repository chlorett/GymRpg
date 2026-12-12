using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views.Tabs;

public partial class AnalyticsTabView : UserControl
{
    private readonly IServiceProvider _services;
    private readonly AnalyticsTabViewModel _viewModel;

    public AnalyticsTabView(IServiceProvider services, AnalyticsTabViewModel viewModel)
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

    private void OnTrackWorkoutClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<TrackWorkoutWindow>().Show();

    private void OnOpenMedalsWindowClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MedalsWindow>().Show();

    private void OnOpenPersonalRecordsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<PersonalRecordsWindow>().Show();
}
