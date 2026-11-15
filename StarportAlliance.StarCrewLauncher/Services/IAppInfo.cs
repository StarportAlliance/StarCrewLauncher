namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IAppInfo
{
    string Version { get; }

    bool IsDevelopment { get; }
}
