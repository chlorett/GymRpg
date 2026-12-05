using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace MyApp.Wpf.Views.Tabs;

public partial class LeaderboardTabView : UserControl
{
    private readonly IServiceProvider _services;

    public LeaderboardTabView(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    private void OnLeaderboardClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<LeaderboardWindow>().Show();

    private void OnGymStandingsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymStandingsWindow>().Show();

    private void OnDivisionQualificationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<DivisionQualificationWindow>().Show();

    private void OnHeadToHeadClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<HeadToHeadComparisonWindow>().Show();

    private void OnGymModerationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymModerationWindow>().Show();
}
