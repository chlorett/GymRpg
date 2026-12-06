using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views.Tabs;

public partial class LeaderboardTabView : UserControl
{
    private readonly IServiceProvider _services;
    private readonly LeaderboardViewModel _leaderboard;
    private readonly GymStandingsViewModel _gymStandings;
    private readonly DivisionQualificationViewModel _division;

    public LeaderboardTabView(
        IServiceProvider services,
        LeaderboardViewModel leaderboard,
        GymStandingsViewModel gymStandings,
        DivisionQualificationViewModel division)
    {
        InitializeComponent();
        _services = services;
        _leaderboard = leaderboard;
        _gymStandings = gymStandings;
        _division = division;

        LeaderboardHeader.DataContext = leaderboard;
        LeaderboardTable.DataContext = leaderboard;
        GymStandingsCard.DataContext = gymStandings;
        DivisionCard.DataContext = division;

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _leaderboard.LoadLeaderboardAsync();
        await _gymStandings.InitializeAsync();
        await _division.InitializeAsync();
    }

    private void OnGymStandingsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymStandingsWindow>().Show();

    private void OnDivisionQualificationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<DivisionQualificationWindow>().Show();

    private void OnHeadToHeadClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<HeadToHeadComparisonWindow>().Show();

    private void OnGymModerationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymModerationWindow>().Show();
}
