namespace StarportAlliance.StarCrewLauncher.Services;

internal interface ISteamClient
{
    bool IsSteamRunning();

    bool TryStartSteam();
}
