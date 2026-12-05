using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace MyApp.Wpf.Views.Tabs;

public partial class CalendarTabView : UserControl
{
    private readonly IServiceProvider _services;

    public CalendarTabView(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    private void OnWorkoutSessionsClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutSessionsWindow>().Show();

    private void OnMicrocyclePlannerClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<MicrocyclePlannerWindow>().Show();

    private void OnManageTemplatesClick(object sender, RoutedEventArgs e) =>
        _services.GetRequiredService<WorkoutTemplatesWindow>().Show();
}
