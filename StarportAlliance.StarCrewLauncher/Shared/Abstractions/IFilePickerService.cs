namespace StarportAlliance.StarCrewLauncher.Shared.Abstractions;

internal interface IFilePickerService
{
    void AttachHostWindow(nint windowHandle);

    Task<string?> PickBackgroundImageAsync();
}
