using CommunityToolkit.Mvvm.ComponentModel;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed partial class InstanceItemViewModel : ObservableObject
{
    private readonly AppStrings _strings;

    public InstanceItemViewModel(GameInstance instance, AppStrings strings)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(strings);
        _strings = strings;
        Instance = instance;
        VersionTag = instance.GameVersionLabel ?? strings.GetString("Instances_UnknownVersion");
        HasIssue = instance.State != InstanceState.Ready;
        IssueText = HasIssue ? InstanceStateText.Get(strings, instance.State) : string.Empty;
        IsFavorite = instance.IsFavorite;
    }

    public GameInstance Instance { get; private set; }

    public string Name => Instance.Name;

    public string VersionTag { get; }

    public bool HasIssue { get; }

    public string IssueText { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotFavorite))]
    [NotifyPropertyChangedFor(nameof(IsFavoriteStarVisible))]
    [NotifyPropertyChangedFor(nameof(FavoriteToolTip))]
    public partial bool IsFavorite { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFavoriteStarVisible))]
    public partial bool IsHovered { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFavoriteStarVisible))]
    public partial bool IsFavoriteButtonFocused { get; set; }

    public bool IsNotFavorite => !IsFavorite;

    public bool IsFavoriteStarVisible => IsFavorite || IsHovered || IsFavoriteButtonFocused;

    public string FavoriteToolTip =>
        _strings.GetString(IsFavorite ? "Instances_Unfavorite" : "Instances_Favorite");

    partial void OnIsFavoriteChanged(bool value)
    {
        if (Instance.IsFavorite != value)
        {
            Instance = Instance with { IsFavorite = value };
        }
    }
}
