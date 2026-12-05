using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace MyApp.Wpf.Views.Tabs;

public partial class HomeTabView : UserControl
{
    private readonly IServiceProvider _services;

    public HomeTabView(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    private void OnTrackWorkoutClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<TrackWorkoutWindow>().Show();

    private void OnExerciseCatalogClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<ExerciseCatalogWindow>().Show();

    private void OnCreateTemplateClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<CreateTemplateWindow>().Show();

    private void OnManageTemplatesClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutTemplatesWindow>().Show();

    private void OnWorkoutSessionsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutSessionsWindow>().Show();

    private void OnMicrocyclePlannerClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MicrocyclePlannerWindow>().Show();

    private void OnUserProgressClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<UserProgressWindow>().Show();
}
