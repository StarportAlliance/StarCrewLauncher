using StarCrewLauncher.Features.Instances;
using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Tests;

internal sealed class LaunchGateRulesTests
{
    [Test]
    [Arguments(
        true,
        true,
        true,
        true,
        SteamConnectionState.LoggedOn,
        true,
        0,
        LaunchGateAction.Cancelled
    )]
    [Arguments(
        false,
        false,
        false,
        false,
        SteamConnectionState.Unknown,
        false,
        0,
        LaunchGateAction.WaitForSteamProcess
    )]
    [Arguments(
        false,
        false,
        false,
        false,
        SteamConnectionState.Unknown,
        false,
        14.99,
        LaunchGateAction.WaitForSteamProcess
    )]
    [Arguments(
        false,
        false,
        false,
        false,
        SteamConnectionState.Unknown,
        false,
        15,
        LaunchGateAction.FailSteamExited
    )]
    [Arguments(
        false,
        true,
        false,
        true,
        SteamConnectionState.LoggedOn,
        true,
        0,
        LaunchGateAction.WaitForSteamOnline
    )]
    [Arguments(
        false,
        true,
        true,
        false,
        SteamConnectionState.LoggedOn,
        true,
        0,
        LaunchGateAction.WaitForSteamOnline
    )]
    [Arguments(
        false,
        true,
        true,
        true,
        SteamConnectionState.LoggedOff,
        true,
        0,
        LaunchGateAction.WaitForSteamOnline
    )]
    [Arguments(
        false,
        true,
        true,
        true,
        SteamConnectionState.Connecting,
        false,
        0,
        LaunchGateAction.WaitForSteamOnline
    )]
    [Arguments(
        false,
        true,
        true,
        true,
        SteamConnectionState.LoggingOn,
        false,
        0,
        LaunchGateAction.WaitForSteamOnline
    )]
    [Arguments(
        false,
        true,
        true,
        true,
        SteamConnectionState.Unknown,
        false,
        0,
        LaunchGateAction.WaitForSteamOnline
    )]
    [Arguments(
        false,
        true,
        true,
        true,
        SteamConnectionState.LoggedOn,
        false,
        0,
        LaunchGateAction.RunSteamProbe
    )]
    [Arguments(
        false,
        true,
        true,
        true,
        SteamConnectionState.LoggedOn,
        true,
        0,
        LaunchGateAction.LaunchGame
    )]
    public async Task EvaluateGateCoversReadinessCancelAndFifteenSecondGrace(
        bool isCancelled,
        bool steamRunning,
        bool activeSteamProcess,
        bool hasActiveUser,
        SteamConnectionState logState,
        bool steamWorksReady,
        double secondsSinceSteamMissing,
        LaunchGateAction expected
    )
    {
        LaunchGateSnapshot snapshot = new(
            isCancelled,
            steamRunning,
            activeSteamProcess,
            hasActiveUser,
            logState,
            steamWorksReady,
            secondsSinceSteamMissing
        );

        await Assert.That(LaunchGateRules.Evaluate(snapshot)).IsEqualTo(expected);
    }

    [Test]
    [Arguments(true, 10, GameSurvivalAction.FailedExited)]
    [Arguments(true, 2.5, GameSurvivalAction.FailedExited)]
    [Arguments(false, 0, GameSurvivalAction.Confirming)]
    [Arguments(false, 2.49, GameSurvivalAction.Confirming)]
    [Arguments(false, 2.5, GameSurvivalAction.Succeeded)]
    public async Task EvaluateGameSurvivalLocksTwoPointFiveSecondWindow(
        bool processExited,
        double elapsedSeconds,
        GameSurvivalAction expected
    ) =>
        await Assert
            .That(LaunchGateRules.EvaluateGameSurvival(processExited, elapsedSeconds))
            .IsEqualTo(expected);
}
