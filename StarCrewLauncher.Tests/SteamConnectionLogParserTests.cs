using StarCrewLauncher.Features.Instances;
using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Tests;

internal sealed class SteamConnectionLogParserTests
{
    [Test]
    [Arguments(
        "Client version: 100\r\n[Logged On, 4, 11] [U:1:123] old session online\r\nClient version: 101\r\n[Logged Off, 0, 0] [U:1:0] CCMInterface::SetSteamID",
        SteamConnectionState.LoggedOff
    )]
    [Arguments(
        "Client version: 101\r\n[Logged On, 4, 11] [U:1:123] first\r\nClient version: 102\r\n",
        SteamConnectionState.LoggedOff
    )]
    [Arguments(
        "[2027-01-02 13:22:42] Client version: 1798075442\r\n[2027-01-02 13:22:42] [Logged Off, 0, 0] [U:1:0] CCMInterface::SetSteamID\r\n[2027-01-02 13:22:45] [Connecting, 4, 0] PingWebSocketCM\r\n[2027-01-02 13:24:13] [Connected, 4, 11] Logging on\r\n[2027-01-02 13:24:13] [Logging On, 4, 11] Using JWT\r\n[2027-01-02 13:24:13] [Logged On, 4, 11] RecvMsgClientLogOnResponse() : processing complete",
        SteamConnectionState.LoggedOn
    )]
    [Arguments(
        "[Logged On, 4, 11] [U:1:1261677957] RecvMsgClientLogOnResponse() : processing complete\r\n[Logged Off, 4, 0] [U:1:1261677957] StartAutoReconnect() will start in 21.0 seconds",
        SteamConnectionState.LoggedOff
    )]
    [Arguments(
        "[Logged On, 4, 11] online\r\n[Connecting, 4, 0] reconnecting\r\n[Logging On, 4, 11] Using JWT",
        SteamConnectionState.LoggingOn
    )]
    [Arguments(
        "partial tail without session header\r\n[Logged On, 4, 11] [U:1:123] RecvMsgClientLogOnResponse() : processing complete\r\n",
        SteamConnectionState.LoggedOn
    )]
    [Arguments(
        "Client version: 100\r\n[Logged Off, 0, 0] Log session ended\r\n[Connecting, 4, 0] PingWebSocketCM",
        SteamConnectionState.Connecting
    )]
    [Arguments("Client version: 100\r\nno state lines yet", SteamConnectionState.LoggedOff)]
    [Arguments("", SteamConnectionState.Unknown)]
    [Arguments("unrelated log line", SteamConnectionState.Unknown)]
    public async Task ParseUsesLatestStateInCurrentSession(
        string logTail,
        SteamConnectionState expected
    ) => await Assert.That(SteamConnectionLogParser.Parse(logTail)).IsEqualTo(expected);
}
