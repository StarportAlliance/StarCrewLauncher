using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace StarportAlliance.StarCrewLauncher.Features.Appearance;

internal sealed partial class BackgroundCardViewModel : ObservableObject
{
    private readonly Action<BackgroundCardViewModel>? _select;
    private readonly AppearanceViewModel? _owner;
    private int _thumbnailVersion;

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
        Thumbnail = new BitmapImage(new Uri(imageSource));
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
        _ = UpdateThumbnailAsync();
    }

    public string Id { get; } = string.Empty;

    [ObservableProperty]
    public partial string DisplayName { get; set; }

    [ObservableProperty]
    public partial ImageSource? Thumbnail { get; set; }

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
                _ = UpdateThumbnailAsync();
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
                _ = UpdateThumbnailAsync();
                break;
        }
    }

    private async Task UpdateThumbnailAsync()
    {
        if (_owner is null)
        {
            return;
        }

        int version = ++_thumbnailVersion;
        string? path = _owner.BackgroundImagePath;
        if (path is null)
        {
            Thumbnail = null;
            return;
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            BitmapImage bitmap = new();
            await bitmap.SetSourceAsync(stream.AsRandomAccessStream());
            if (version == _thumbnailVersion)
            {
                Thumbnail = bitmap;
            }
        }
        catch (Exception)
        {
            if (version == _thumbnailVersion)
            {
                Thumbnail = null;
            }
        }
    }
}
