using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views.Tabs;

public partial class HomeTabView : UserControl
{
    private readonly IServiceProvider _services;
    private readonly WorkoutTemplatesViewModel _templates;
    private readonly WorkoutSessionsViewModel _sessions;
    private readonly UserProgressViewModel _progress;
    private readonly LeaderboardViewModel _leaderboard;

    public HomeTabView(
        IServiceProvider services,
        WorkoutTemplatesViewModel templates,
        WorkoutSessionsViewModel sessions,
        UserProgressViewModel progress,
        LeaderboardViewModel leaderboard)
    {
        InitializeComponent();
        _services = services;
        _templates = templates;
        _sessions = sessions;
        _progress = progress;
        _leaderboard = leaderboard;

        HubCard.DataContext = templates;
        SessionsCard.DataContext = sessions;
        ProgressCard.DataContext = progress;
        ActivityCard.DataContext = progress;
        LeaderboardCard.DataContext = leaderboard;

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _templates.LoadTemplatesAsync();
        await _sessions.LoadAsync();
        await _progress.LoadProgressAsync();
        await _leaderboard.LoadLeaderboardAsync();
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

    private void OnUserProgressClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<UserProgressWindow>().Show();
}
