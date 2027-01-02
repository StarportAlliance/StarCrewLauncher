using CommunityToolkit.Mvvm.ComponentModel;
using StarCrewLauncher.Features.Instances.Models;
using StarCrewLauncher.Shared.Services;

namespace StarCrewLauncher.Features.Instances;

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
        CustomTags = instance.CustomTags;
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddCustomTag))]
    [NotifyPropertyChangedFor(nameof(TagItems))]
    public partial IReadOnlyList<string> CustomTags { get; set; }

    public bool CanAddCustomTag => CustomTags.Count < CustomTagRules.MaxCount;

    public IReadOnlyList<InstanceTagItem> TagItems
    {
        get
        {
            List<InstanceTagItem> items = new(CustomTags.Count + 2);
            items.Add(new InstanceTagItem(VersionTag, InstanceTagKind.Version));
            if (HasIssue)
            {
                items.Add(new InstanceTagItem(IssueText, InstanceTagKind.Issue));
            }
            foreach (string tag in CustomTags)
            {
                items.Add(new InstanceTagItem(tag, InstanceTagKind.Custom));
            }
            return items;
        }
    }

    public void UpdateCustomTags(IReadOnlyList<string> customTags)
    {
        Instance = Instance with { CustomTags = customTags };
        CustomTags = customTags;
    }

    partial void OnIsFavoriteChanged(bool value)
    {
        if (Instance.IsFavorite != value)
        {
            Instance = Instance with { IsFavorite = value };
        }
    }
}
