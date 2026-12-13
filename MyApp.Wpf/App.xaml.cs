using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MyApp.Application;
using MyApp.Infrastructure;
using MyApp.Infrastructure.Data;
using MyApp.Wpf.Services;
using MyApp.Wpf.ViewModels;
using MyApp.Wpf.Views;
using MyApp.Wpf.Views.Tabs;
using Serilog;

namespace MyApp.Wpf;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureAppConfiguration(config => config.AddJsonFile("appsettings.Local.json", optional: true))
            .UseSerilog((context, logger) => logger
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
                .Enrich.WithProperty("Application", "PulseForge")
                .WriteTo.Console()
                .WriteTo.Seq(context.Configuration["Seq:Url"]
                    ?? throw new InvalidOperationException("Seq:Url не задано.")))
            .ConfigureServices((context, services) => ConfigureServices(context.Configuration, services))
            .Build();

        await _host.StartAsync();
        await DatabaseInitializer.InitializeAsync(_host.Services);
        var authWindow = _host.Services.GetRequiredService<AuthWindow>();
        MainWindow = authWindow;
        authWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        await Log.CloseAndFlushAsync();
        base.OnExit(e);
    }

    private static void ConfigureServices(IConfiguration configuration, IServiceCollection services)
    {
        services.AddApplication();
        services.AddInfrastructure(configuration);

        services.AddSingleton<CurrentUserSession>();
        services.AddTransient<MainWindow>();
        services.AddTransient<AuthWindow>();
        services.AddTransient<AuthWindowViewModel>();
        services.AddTransient<DeleteAccountWindow>();
        services.AddTransient<DeleteAccountViewModel>();
        services.AddTransient<CreateStaffAccountWindow>();
        services.AddTransient<CreateStaffAccountViewModel>();

        // --- Вкладки одно­віконного Shell (Views/Tabs) ---
        services.AddTransient<HomeTabView>();
        services.AddTransient<CalendarTabView>();
        services.AddTransient<CalendarTabViewModel>();
        services.AddTransient<LeaderboardTabView>();
        services.AddTransient<AnalyticsTabView>();
        services.AddTransient<AnalyticsTabViewModel>();
        services.AddTransient<ProfileRecoveryTabView>();
        services.AddTransient<ProfileRecoveryTabViewModel>();

        // --- Денис ---
        services.AddTransient<LoginWindow>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterWindow>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<ChangePasswordWindow>();
        services.AddTransient<ChangePasswordViewModel>();
        services.AddTransient<AccountAffiliationWindow>();
        services.AddTransient<AccountAffiliationViewModel>();
        services.AddTransient<GymModerationWindow>();
        services.AddTransient<GymModerationViewModel>();
        services.AddTransient<GymStandingsWindow>();
        services.AddTransient<GymStandingsViewModel>();
        services.AddTransient<DivisionQualificationWindow>();
        services.AddTransient<DivisionQualificationViewModel>();
        services.AddTransient<HeadToHeadComparisonWindow>();
        services.AddTransient<HeadToHeadComparisonViewModel>();

        // --- Назар ---
        services.AddTransient<TrackWorkoutWindow>();
        services.AddTransient<TrackWorkoutViewModel>();
        services.AddTransient<UserProgressWindow>();
        services.AddTransient<UserProgressViewModel>();
        services.AddTransient<LeaderboardWindow>();
        services.AddTransient<LeaderboardViewModel>();
        services.AddTransient<MedalsWindow>();
        services.AddTransient<MedalsViewModel>();
        services.AddTransient<MuscleLoadWindow>();
        services.AddTransient<MuscleLoadViewModel>();
        services.AddTransient<PersonalRecordsWindow>();
        services.AddTransient<PersonalRecordsViewModel>();
        services.AddTransient<RecoveryWindow>();
        services.AddTransient<RecoveryViewModel>();
        services.AddTransient<StrengthStandardsWindow>();
        services.AddTransient<StrengthStandardsViewModel>();

        // --- Софія ---
        services.AddTransient<CreateTemplateWindow>();
        services.AddTransient<CreateTemplateViewModel>();
        services.AddTransient<WorkoutTemplatesWindow>();
        services.AddTransient<WorkoutTemplatesViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<ProfileWindow>();
        services.AddTransient<ExerciseCatalogViewModel>();
        services.AddTransient<ExerciseCatalogWindow>();
        services.AddTransient<WorkoutSessionsViewModel>();
        services.AddTransient<WorkoutSessionsWindow>();
        services.AddTransient<SessionExecutionViewModel>();
        services.AddTransient<MicrocycleViewModel>();
        services.AddTransient<MicrocyclePlannerWindow>();
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled exception");
        MessageBox.Show("Сталася неочікувана помилка. Деталі записано в журнал.", "PulseForge", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
