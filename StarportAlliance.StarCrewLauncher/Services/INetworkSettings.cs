namespace StarportAlliance.StarCrewLauncher.Services;

internal interface INetworkSettings
{
    int AuthCacheSeconds { get; set; }

    int TimeoutSeconds { get; set; }
}
