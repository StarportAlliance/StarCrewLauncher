namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IFilePickerService
{
    void AttachHostWindow(nint windowHandle);

    Task<string?> PickBackgroundImageAsync();
}
