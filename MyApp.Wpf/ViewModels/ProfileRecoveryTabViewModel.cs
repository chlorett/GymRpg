using System.Collections.Specialized;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using MyApp.Application.Dtos;
using MyApp.Domain.Enums;
using MyApp.Wpf.Services;

namespace MyApp.Wpf.ViewModels;

public sealed partial class ProfileRecoveryTabViewModel : ObservableObject
{
    private static readonly SolidColorBrush RecoveredBrush = CreateFrozenBrush("#F8FAFC");
    private static readonly SolidColorBrush RecoveringBrush = CreateFrozenBrush("#FACC15");
    private static readonly SolidColorBrush OvertrainedBrush = CreateFrozenBrush("#EF4444");

    private readonly CurrentUserSession _userSession;

    [ObservableProperty]
    private Brush _chestBrush = RecoveredBrush;

    [ObservableProperty]
    private string _chestTooltip = "Груди — відновлено";

    [ObservableProperty]
    private Brush _absBrush = RecoveredBrush;

    [ObservableProperty]
    private string _absTooltip = "Прес / Кор — відновлено";

    [ObservableProperty]
    private Brush _shouldersBrush = RecoveredBrush;

    [ObservableProperty]
    private string _shouldersTooltip = "Плечі — відновлено";

    [ObservableProperty]
    private Brush _bicepsBrush = RecoveredBrush;

    [ObservableProperty]
    private string _bicepsTooltip = "Біцепс / Руки — відновлено";

    [ObservableProperty]
    private Brush _quadsBrush = RecoveredBrush;

    [ObservableProperty]
    private string _quadsTooltip = "Квадрицепси / Ноги — відновлено";

    [ObservableProperty]
    private Brush _upperBackBrush = RecoveredBrush;

    [ObservableProperty]
    private string _upperBackTooltip = "Спина / Трапеція — відновлено";

    [ObservableProperty]
    private Brush _tricepsBrush = RecoveredBrush;

    [ObservableProperty]
    private string _tricepsTooltip = "Трицепс — відновлено";

    [ObservableProperty]
    private Brush _glutesBrush = RecoveredBrush;

    [ObservableProperty]
    private string _glutesTooltip = "Сідниці — відновлено";

    [ObservableProperty]
    private Brush _hamstringsBrush = RecoveredBrush;

    [ObservableProperty]
    private string _hamstringsTooltip = "Задня поверхня стегна — відновлено";

    [ObservableProperty]
    private Brush _calvesBrush = RecoveredBrush;

    [ObservableProperty]
    private string _calvesTooltip = "Литки — відновлено";

    public ProfileRecoveryTabViewModel(
        RecoveryViewModel recovery,
        ProfileViewModel profile,
        CurrentUserSession userSession)
    {
        Recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));

        Recovery.MuscleRecoveryItems.CollectionChanged += OnMuscleRecoveryItemsChanged;
        UpdateMuscleMapVisuals();
    }

    public RecoveryViewModel Recovery { get; }

    public ProfileViewModel Profile { get; }

    public string UserName => _userSession.UserName;

    public string UserInitials => GetInitials(_userSession.UserName);

    public string RoleBadgeText => $"Роль: {_userSession.Role} • ID: {_userSession.UserId}";

    public bool IsAdmin => _userSession.Role == UserRole.Admin;

    public async Task InitializeAsync()
    {
        await Profile.InitializeAsync();
        UpdateMuscleMapVisuals();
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

    private static (Brush Brush, string Tooltip) ResolveZone(
        IEnumerable<MuscleRecoveryStatusItemDto> items,
        string fallbackLabel,
        params string[] keywords)
    {
        var match = items.FirstOrDefault(item =>
            Array.Exists(keywords, k => item.MuscleGroupName.Contains(k, StringComparison.OrdinalIgnoreCase)));

        if (match is null)
        {
            return (RecoveredBrush, $"{fallbackLabel}: 0% втоми • Відновлено");
        }

        var brush = ResolveFatigueBrush(match.FatiguePercent);
        var tooltip = $"{match.MuscleGroupName} — втома {match.FatiguePercent}%, готовність {match.ReadinessPercent}% ({match.RecoveryStatusText})\n{match.RecommendationText}";
        return (brush, tooltip);
    }

    private static Brush ResolveFatigueBrush(int fatiguePercent)
    {
        if (fatiguePercent >= 70)
        {
            return OvertrainedBrush;
        }

        if (fatiguePercent >= 35)
        {
            return RecoveringBrush;
        }

        return RecoveredBrush;
    }

    private static SolidColorBrush CreateFrozenBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private void OnMuscleRecoveryItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateMuscleMapVisuals();
    }

    private void UpdateMuscleMapVisuals()
    {
        var items = Recovery.MuscleRecoveryItems;

        (ChestBrush, ChestTooltip) = ResolveZone(items, "Груди", "груд", "chest", "pec");
        (AbsBrush, AbsTooltip) = ResolveZone(items, "Прес / Кор", "прес", "кор", "abs", "core");
        (ShouldersBrush, ShouldersTooltip) = ResolveZone(items, "Плечі / Дельти", "плеч", "дельт", "shoulder", "delt");
        (BicepsBrush, BicepsTooltip) = ResolveZone(items, "Біцепс / Руки", "біцеп", "рук", "bicep", "arm");
        (QuadsBrush, QuadsTooltip) = ResolveZone(items, "Квадрицепси / Ноги", "квадр", "ног", "стегн", "quad", "leg");
        (UpperBackBrush, UpperBackTooltip) = ResolveZone(items, "Спина / Трапеція", "спин", "трапец", "широк", "back", "lat", "trap");
        (TricepsBrush, TricepsTooltip) = ResolveZone(items, "Трицепс", "трицеп", "tricep", "рук", "arm");
        (GlutesBrush, GlutesTooltip) = ResolveZone(items, "Сідниці", "сідниц", "glute", "ног", "leg");
        (HamstringsBrush, HamstringsTooltip) = ResolveZone(items, "Задня поверхня стегна", "задн", "біцепс стегна", "hamstring", "ног", "leg");
        (CalvesBrush, CalvesTooltip) = ResolveZone(items, "Литки", "литк", "ікр", "calf", "calves", "ног", "leg");
    }
}
