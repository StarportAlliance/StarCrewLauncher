using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Features.Instances;

internal static class SteamConnectionLogParser
{
    public static SteamConnectionState Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        SteamConnectionState state = SteamConnectionState.Unknown;
        using StringReader reader = new(text);
        while (reader.ReadLine() is { } line)
        {
            if (line.Contains("Client version:", StringComparison.Ordinal))
            {
                state = SteamConnectionState.LoggedOff;
                continue;
            }

            if (line.Contains("[Logged On", StringComparison.Ordinal))
            {
                state = SteamConnectionState.LoggedOn;
            }
            else if (
                line.Contains("[Logged Off", StringComparison.Ordinal)
                || line.Contains("[Logging Off", StringComparison.Ordinal)
            )
            {
                state = SteamConnectionState.LoggedOff;
            }
            else if (line.Contains("[Logging On", StringComparison.Ordinal))
            {
                state = SteamConnectionState.LoggingOn;
            }
            else if (line.Contains("[Connecting", StringComparison.Ordinal))
            {
                state = SteamConnectionState.Connecting;
            }
        }

        return state;
    }
}
