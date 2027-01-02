using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Features.Instances;

internal static class LaunchGateRules
{
    public const double SteamMissingGraceSeconds = 15;

    public const double GameSurvivalSeconds = 2.5;

    public static LaunchGateAction Evaluate(LaunchGateSnapshot snapshot)
    {
        if (snapshot.IsCancelled)
        {
            return LaunchGateAction.Cancelled;
        }

        if (!snapshot.SteamRunning)
        {
            return snapshot.SecondsSinceSteamMissing >= SteamMissingGraceSeconds
                ? LaunchGateAction.FailSteamExited
                : LaunchGateAction.WaitForSteamProcess;
        }

        if (
            !snapshot.ActiveSteamProcess
            || !snapshot.HasActiveUser
            || snapshot.LogState != SteamConnectionState.LoggedOn
        )
        {
            return LaunchGateAction.WaitForSteamOnline;
        }

        return snapshot.SteamWorksReady
            ? LaunchGateAction.LaunchGame
            : LaunchGateAction.RunSteamProbe;
    }

    public static GameSurvivalAction EvaluateGameSurvival(
        bool processExited,
        double elapsedSeconds
    ) =>
        processExited ? GameSurvivalAction.FailedExited
        : elapsedSeconds >= GameSurvivalSeconds ? GameSurvivalAction.Succeeded
        : GameSurvivalAction.Confirming;
}
