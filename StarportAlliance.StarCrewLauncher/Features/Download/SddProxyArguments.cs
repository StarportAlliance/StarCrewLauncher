using System.Globalization;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal static class SddProxyArguments
{
    public static void Append(
        List<string> arguments,
        NetworkSettings network,
        bool bypassDownload = false
    )
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(network);

        string value = network.ProxyMode switch
        {
            NetworkProxyMode.System => "system",
            NetworkProxyMode.Custom when network.IsCustomProxyConfigured =>
                $"http://{network.ProxyHost}:{network.ProxyPort.ToString(CultureInfo.InvariantCulture)}",
            _ => string.Empty,
        };
        if (value.Length == 0)
        {
            return;
        }

        arguments.Add("-proxy");
        arguments.Add(value);
        if (bypassDownload)
        {
            arguments.Add("-proxy-bypass-download");
        }
    }
}
