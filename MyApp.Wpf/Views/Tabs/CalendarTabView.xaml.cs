using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views.Tabs;

public partial class CalendarTabView : UserControl
{
    private readonly IServiceProvider _services;
    private readonly CalendarTabViewModel _viewModel;

    public CalendarTabView(IServiceProvider services, CalendarTabViewModel viewModel)
    {
        InitializeComponent();
        _services = services;
        _viewModel = viewModel;

        DataContext = viewModel;
        MicrocycleCard.DataContext = viewModel.Microcycle;

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.LoadAsync();
    }

    private void OnWorkoutSessionsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutSessionsWindow>().Show();

    private void OnMicrocyclePlannerClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MicrocyclePlannerWindow>().Show();

    private void OnManageTemplatesClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutTemplatesWindow>().Show();
}
