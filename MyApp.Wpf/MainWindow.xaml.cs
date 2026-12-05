using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.Services;
using MyApp.Wpf.Views;
using MyApp.Wpf.Views.Tabs;

namespace MyApp.Wpf;

public partial class MainWindow : Window
{
    private readonly IServiceProvider _services;
    private readonly CurrentUserSession _userSession;
    private string _currentTabKey = "Home";

    public MainWindow(IServiceProvider services, CurrentUserSession userSession)
    {
        InitializeComponent();
        _services = services;
        _userSession = userSession;
        UpdateActiveUserDisplay();
        _userSession.SessionChanged += OnSessionChanged;
        ShowTab("Home");
    }

    private static string GetInitials(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return "PF";
        }

        return userName.Length >= 2
            ? userName[..2].ToUpperInvariant()
            : userName.ToUpperInvariant();
    }

    private void OnSessionChanged()
    {
        Dispatcher.Invoke(() =>
        {
            UpdateActiveUserDisplay();
            ShowTab(_currentTabKey);
        });
    }

    private void UpdateActiveUserDisplay()
    {
        ActiveUserText.Text = $"{_userSession.UserName} (ID: {_userSession.UserId})";
        AvatarInitialsText.Text = GetInitials(_userSession.UserName);
    }

    private void OnNavTabChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        if (ReferenceEquals(sender, HomeNavButton))
        {
            ShowTab("Home");
        }
        else if (ReferenceEquals(sender, CalendarNavButton))
        {
            ShowTab("Calendar");
        }
        else if (ReferenceEquals(sender, LeaderboardNavButton))
        {
            ShowTab("Leaderboard");
        }
        else if (ReferenceEquals(sender, AnalyticsNavButton))
        {
            ShowTab("Analytics");
        }
        else if (ReferenceEquals(sender, ProfileNavButton))
        {
            ShowTab("Profile");
        }
    }

    private void ShowTab(string tabKey)
    {
        _currentTabKey = tabKey;
        ActiveTabHost.Content = tabKey switch
        {
            "Home" => _services.GetRequiredService<HomeTabView>(),
            "Calendar" => _services.GetRequiredService<CalendarTabView>(),
            "Leaderboard" => _services.GetRequiredService<LeaderboardTabView>(),
            "Analytics" => _services.GetRequiredService<AnalyticsTabView>(),
            "Profile" => _services.GetRequiredService<ProfileRecoveryTabView>(),
            _ => _services.GetRequiredService<HomeTabView>(),
        };
    }

    private void OnLoginClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<LoginWindow>().Show();

    private void OnRegisterClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<RegisterWindow>().Show();
}
