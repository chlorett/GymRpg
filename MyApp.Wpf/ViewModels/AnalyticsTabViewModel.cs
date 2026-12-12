using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MyApp.Wpf.ViewModels;

public sealed partial class AnalyticsTabViewModel : ObservableObject
{
    public AnalyticsTabViewModel(
        UserProgressViewModel progress,
        StrengthStandardsViewModel strength,
        PersonalRecordsViewModel records,
        MedalsViewModel medals)
    {
        Progress = progress ?? throw new ArgumentNullException(nameof(progress));
        Strength = strength ?? throw new ArgumentNullException(nameof(strength));
        Records = records ?? throw new ArgumentNullException(nameof(records));
        Medals = medals ?? throw new ArgumentNullException(nameof(medals));
    }

    public UserProgressViewModel Progress { get; }

    public StrengthStandardsViewModel Strength { get; }

    public PersonalRecordsViewModel Records { get; }

    public MedalsViewModel Medals { get; }

    public async Task InitializeAsync()
    {
        await Progress.LoadProgressAsync();
        await Records.LoadOverviewAsync(preserveStatus: false);
        await Medals.LoadMedalsAsync();
    }

    [RelayCommand]
    public async Task RefreshAllAsync()
    {
        await Progress.LoadProgressAsync();
        await Strength.LoadOverviewAsync();
        await Records.LoadOverviewAsync(preserveStatus: false);
        await Medals.LoadMedalsAsync();
    }
}
