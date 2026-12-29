using StarportAlliance.StarCrewLauncher.Features.Download;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarCrewLauncher.Tests;

internal sealed class SddProtocolAndProxyTests
{
    [Test]
    [Arguments("")]
    [Arguments("trace connecting to depot")]
    [Arguments("{broken-json")]
    [Arguments("[]")]
    [Arguments("{\"name\":\"start\"}")]
    [Arguments("{\"event\":123}")]
    public async Task ParseEventsIgnoresNoiseAndMalformedLines(string noise)
    {
        List<SddEvent> events = SddEventParser.ParseEvents([noise]);
        await Assert.That(events.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ParseEventsMixedStreamKeepsOnlyValidEventsInOrder()
    {
        List<SddEvent> events = SddEventParser.ParseEvents([
            "trace boot",
            "{\"event\":\"start\",\"appId\":945360}",
            "",
            "{bad",
            "{\"event\":\"progress\",\"percent\":42}",
            "{\"event\":\"error\",\"code\":\"DEPOT_FAIL\"}",
        ]);

        await Assert.That(events.Count).IsEqualTo(3);
        await Assert.That(events[0].Name).IsEqualTo("start");
        await Assert.That(events[0].Payload.GetProperty("appId").GetInt32()).IsEqualTo(945360);
        await Assert.That(events[1].Name).IsEqualTo("progress");
        await Assert.That(events[1].Payload.GetProperty("percent").GetInt32()).IsEqualTo(42);
        await Assert.That(events[2].Name).IsEqualTo("error");
        await Assert
            .That(events[2].Payload.GetProperty("code").GetString())
            .IsEqualTo("DEPOT_FAIL");
    }

    [Test]
    public async Task TryParseEventValidSingleLinePreservesPayloadClone()
    {
        SddEvent? item = SddEventParser.TryParseEvent("{\"event\":\"qr\",\"data\":\"scl://code\"}");
        await Assert.That(item).IsNotNull();
        await Assert.That(item!.Name).IsEqualTo("qr");
        await Assert.That(item.Payload.GetProperty("data").GetString()).IsEqualTo("scl://code");
    }

    [Test]
    [Arguments("Off", "", 8080, false, new string[0])]
    [Arguments("Off", "", 8080, true, new string[0])]
    [Arguments("System", "", 8080, false, new[] { "-proxy", "system" })]
    [Arguments("System", "", 8080, true, new[] { "-proxy", "system", "-proxy-bypass-download" })]
    [Arguments("Custom", "127.0.0.1", 7890, false, new[] { "-proxy", "http://127.0.0.1:7890" })]
    [Arguments(
        "Custom",
        " 127.0.0.1 ",
        10808,
        true,
        new[] { "-proxy", "http://127.0.0.1:10808", "-proxy-bypass-download" }
    )]
    [Arguments("Custom", "", 7890, true, new string[0])]
    public async Task SddProxyArgumentsAppendsExpectedFlags(
        string modeName,
        string host,
        int port,
        bool bypass,
        string[] expected
    )
    {
        NetworkSettings settings = new(new Dictionary<string, object>())
        {
            ProxyMode = Enum.Parse<NetworkProxyMode>(modeName),
            ProxyHost = host,
            ProxyPort = port,
        };
        List<string> args = ["existing"];

        SddProxyArguments.Append(args, settings, bypass);

        await Assert.That(args.Count).IsEqualTo(expected.Length + 1);
        await Assert.That(args[0]).IsEqualTo("existing");
        for (int i = 0; i < expected.Length; i++)
        {
            await Assert.That(args[i + 1]).IsEqualTo(expected[i]);
        }
    }

    [Test]
    [Arguments("off", NetworkProxyMode.Off)]
    [Arguments("SYSTEM", NetworkProxyMode.System)]
    [Arguments("custom", NetworkProxyMode.Custom)]
    [Arguments("bogus", NetworkProxyMode.Off)]
    public async Task NetworkSettingsParsesProxyModeFromRawStore(
        string raw,
        NetworkProxyMode expected
    )
    {
        NetworkSettings settings = new(
            new Dictionary<string, object> { [NetworkSettings.ProxyModeKey] = raw }
        );
        await Assert.That(settings.ProxyMode).IsEqualTo(expected);
    }

    [Test]
    [Arguments(0, 1)]
    [Arguments(1080, 1080)]
    [Arguments(70000, 65535)]
    public async Task NetworkSettingsClampsProxyPortToAllowedRange(int raw, int expected)
    {
        NetworkSettings settings = new(
            new Dictionary<string, object> { [NetworkSettings.ProxyPortKey] = raw }
        );
        await Assert.That(settings.ProxyPort).IsEqualTo(expected);
    }
}
