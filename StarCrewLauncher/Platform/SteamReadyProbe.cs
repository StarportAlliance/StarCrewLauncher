using System.Runtime.InteropServices;

namespace StarCrewLauncher.Platform;

internal static class SteamReadyProbe
{
    internal const string ArgumentName = "--steam-ready-probe";

    internal const int ReadyExitCode = 0;
    internal const int NotReadyExitCode = 2;
    internal const int InfrastructureFailureExitCode = 3;

    internal const string SteamApiRelativePath = @"Among Us_Data\Plugins\x86_64\steam_api64.dll";

    private const uint AmongUsAppId = 945360;

    public static bool IsProbeCommand(IReadOnlyList<string> args) =>
        args.Count == 2 && string.Equals(args[0], ArgumentName, StringComparison.Ordinal);

    public static unsafe int Run(string? instanceDirectory)
    {
        if (string.IsNullOrWhiteSpace(instanceDirectory))
        {
            return InfrastructureFailureExitCode;
        }

        string dllPath = Path.Combine(instanceDirectory, SteamApiRelativePath);
        if (!File.Exists(dllPath))
        {
            return InfrastructureFailureExitCode;
        }

        try
        {
            Environment.CurrentDirectory = Path.GetDirectoryName(dllPath)!;
            string appIdText = AmongUsAppId.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            );
            Environment.SetEnvironmentVariable("SteamAppId", appIdText);
            Environment.SetEnvironmentVariable("SteamGameId", appIdText);

            nint handle = NativeLibrary.Load(dllPath);
            nint initAddress = NativeLibrary.GetExport(handle, "SteamAPI_Init");
            nint shutdownAddress = NativeLibrary.GetExport(handle, "SteamAPI_Shutdown");
            nint loggedOnAddress = NativeLibrary.GetExport(handle, "SteamAPI_ISteamUser_BLoggedOn");

            nint userFactoryAddress = IntPtr.Zero;
            for (int version = 1; version <= 40; version++)
            {
                string exportName = FormattableString.Invariant(
                    $"SteamAPI_SteamUser_v{version:D3}"
                );
                if (NativeLibrary.TryGetExport(handle, exportName, out userFactoryAddress))
                {
                    break;
                }

                userFactoryAddress = IntPtr.Zero;
            }

            if (userFactoryAddress == IntPtr.Zero)
            {
                return InfrastructureFailureExitCode;
            }

            byte initialized = ((delegate* unmanaged[Cdecl]<byte>)initAddress)();
            try
            {
                if (initialized == 0)
                {
                    return NotReadyExitCode;
                }

                nint user = ((delegate* unmanaged[Cdecl]<nint>)userFactoryAddress)();
                byte loggedOn =
                    user == IntPtr.Zero
                        ? (byte)0
                        : ((delegate* unmanaged[Cdecl]<nint, byte>)loggedOnAddress)(user);
                return loggedOn != 0 ? ReadyExitCode : NotReadyExitCode;
            }
            finally
            {
                if (initialized != 0)
                {
                    ((delegate* unmanaged[Cdecl]<void>)shutdownAddress)();
                }
            }
        }
        catch (DllNotFoundException)
        {
            return InfrastructureFailureExitCode;
        }
        catch (EntryPointNotFoundException)
        {
            return InfrastructureFailureExitCode;
        }
        catch (BadImageFormatException)
        {
            return InfrastructureFailureExitCode;
        }
        catch (UnauthorizedAccessException)
        {
            return InfrastructureFailureExitCode;
        }
    }
}
