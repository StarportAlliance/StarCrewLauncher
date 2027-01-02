using StarCrewLauncher.Platform;

namespace StarCrewLauncher;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (SteamReadyProbe.IsProbeCommand(args))
        {
            return SteamReadyProbe.Run(args[1]);
        }

        XamlGeneratedProgram.XamlGeneratedMain();
        return 0;
    }
}
