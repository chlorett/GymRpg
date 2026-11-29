using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Wpf.Services;
using MyApp.Wpf.Views;

namespace MyApp.Wpf;

public partial class MainWindow : Window
{
    private readonly IServiceProvider _services;
    private readonly CurrentUserSession _userSession;

    public MainWindow(IServiceProvider services, CurrentUserSession userSession)
    {
        InitializeComponent();
        _services = services;
        _userSession = userSession;
        UpdateActiveUserDisplay();
        _userSession.SessionChanged += UpdateActiveUserDisplay;
    }

    private void UpdateActiveUserDisplay()
    {
        Dispatcher.Invoke(() =>
        {
            ActiveUserText.Text = $"Поточний атлет: {_userSession.UserName} (ID: {_userSession.UserId}) | Тренер: {_userSession.TrainerName} (ID: {_userSession.TrainerId})";
        });
    }

    private void OnLoginClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<LoginWindow>().Show();

    private void OnRegisterClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<RegisterWindow>().Show();

    private void OnTrackWorkoutClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<TrackWorkoutWindow>().Show();

    private void OnExerciseCatalogClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<ExerciseCatalogWindow>().Show();

    private void OnUserProgressClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<UserProgressWindow>().Show();

    private void OnLeaderboardClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<LeaderboardWindow>().Show();

    private void OnGymStandingsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymStandingsWindow>().Show();

    private void OnDivisionQualificationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<DivisionQualificationWindow>().Show();

    private void OnHeadToHeadClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<HeadToHeadComparisonWindow>().Show();

    private void OnMedalsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MedalsWindow>().Show();

    private void OnMuscleLoadClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MuscleLoadWindow>().Show();

    private void OnPersonalRecordsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<PersonalRecordsWindow>().Show();

    private void OnRecoveryClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<RecoveryWindow>().Show();

    private void OnStrengthStandardsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<StrengthStandardsWindow>().Show();

    private void OnCreateTemplateClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<CreateTemplateWindow>().Show();

    private void OnManageTemplatesClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutTemplatesWindow>().Show();

    private void OnProfileClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<ProfileWindow>().Show();

    private void OnChangePasswordClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<ChangePasswordWindow>().Show();

    private void OnAffiliationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<AccountAffiliationWindow>().Show();

    private void OnGymModerationClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<GymModerationWindow>().Show();

    private void OnWorkoutSessionsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutSessionsWindow>().Show();
}
