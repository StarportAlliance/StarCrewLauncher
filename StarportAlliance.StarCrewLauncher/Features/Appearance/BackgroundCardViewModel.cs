using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace StarportAlliance.StarCrewLauncher.Features.Appearance;

internal sealed partial class BackgroundCardViewModel : ObservableObject
{
    private readonly Action<BackgroundCardViewModel>? _select;
    private readonly AppearanceViewModel? _owner;

    internal BackgroundCardViewModel(
        string id,
        string displayName,
        string imageSource,
        Action<BackgroundCardViewModel> select
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageSource);
        ArgumentNullException.ThrowIfNull(select);
        Id = id;
        DisplayName = displayName;
        Thumbnail = imageSource;
        IsImageTile = true;
        _select = select;
    }

    internal BackgroundCardViewModel(AppearanceViewModel owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        _owner = owner;
        DisplayName = owner.BackgroundImageDisplayName;
        owner.PropertyChanged += OnOwnerPropertyChanged;
        ApplyCustomState();
        UpdateThumbnail();
    }

    public string Id { get; } = string.Empty;

    [ObservableProperty]
    public partial string DisplayName { get; set; }

    [ObservableProperty]
    public partial string? Thumbnail { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool IsHighlighted { get; set; }

    [ObservableProperty]
    public partial bool IsImageTile { get; set; }

    [ObservableProperty]
    public partial bool IsAddTile { get; set; }

    [ObservableProperty]
    public partial bool CanRemove { get; set; }

    internal void Detach()
    {
        if (_owner is not null)
        {
            _owner.PropertyChanged -= OnOwnerPropertyChanged;
        }
    }

    [RelayCommand]
    private void Select()
    {
        if (_owner is not null)
        {
            _owner.SelectCustomBackgroundImageCommand.Execute(null);
            return;
        }

        _select?.Invoke(this);
    }

    [RelayCommand]
    private void Remove() => _owner?.RemoveBackgroundImageCommand.Execute(null);

    [RelayCommand]
    private void Add() => _owner?.ChooseBackgroundImageCommand.Execute(null);

    private void ApplyCustomState()
    {
        if (_owner is null)
        {
            return;
        }

        IsImageTile = _owner.HasCustomBackgroundImage;
        IsAddTile = _owner.CanAddBackgroundImage;
        CanRemove = _owner.HasCustomBackgroundImage;
        IsSelected = _owner.IsCustomBackgroundImageSelected;
        IsHighlighted = _owner.IsCustomBackgroundImageHighlighted;
    }

    private void OnOwnerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AppearanceViewModel.BackgroundImageDisplayName):
                DisplayName = _owner!.BackgroundImageDisplayName;
                break;
            case nameof(AppearanceViewModel.HasCustomBackgroundImage):
                ApplyCustomState();
                UpdateThumbnail();
                break;
            case nameof(AppearanceViewModel.CanAddBackgroundImage):
                IsAddTile = _owner!.CanAddBackgroundImage;
                break;
            case nameof(AppearanceViewModel.IsCustomBackgroundImageSelected):
                IsSelected = _owner!.IsCustomBackgroundImageSelected;
                break;
            case nameof(AppearanceViewModel.IsCustomBackgroundImageHighlighted):
                IsHighlighted = _owner!.IsCustomBackgroundImageHighlighted;
                break;
            case nameof(AppearanceViewModel.BackgroundImagePath):
                UpdateThumbnail();
                break;
        }
    }

    private void UpdateThumbnail()
    {
        if (_owner?.BackgroundImagePath is not { Length: > 0 } path)
        {
            Thumbnail = null;
            return;
        }

        Thumbnail = new Uri(path).AbsoluteUri;
    }
}
