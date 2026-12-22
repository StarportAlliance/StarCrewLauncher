using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Platform.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal sealed class SddClient
{
    private const int AmongUsAppId = 945360;
    private const int AmongUsDepotId = 945361;

    private readonly StarDepotDownloaderLocator _locator;
    private readonly ProcessRunner _runner;
    private readonly AppStrings _strings;
    private readonly ILogger<SddClient> _logger;
    private readonly NetworkSettings _network;
    private SddAuthStatus? _cachedStatus;
    private DateTimeOffset _cachedAt;

    public SddClient(
        StarDepotDownloaderLocator locator,
        ProcessRunner runner,
        AppStrings strings,
        ILogger<SddClient> logger,
        NetworkSettings network
    )
    {
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(network);
        _locator = locator;
        _runner = runner;
        _strings = strings;
        _logger = logger;
        _network = network;
    }

    public void InvalidateAuthCache() => _cachedStatus = null;

    public async Task<SddAuthStatus> GetAuthStatusAsync(
        string? accountName,
        bool online = false,
        CancellationToken cancellationToken = default
    )
    {
        bool useOnline = online && !string.IsNullOrWhiteSpace(accountName);
        if (useOnline && TryGetCachedStatus() is { } cached)
        {
            return cached;
        }

        string toolPath = _locator.Find();

        List<string> arguments =
        [
            "-auth-status",
            "--json",
            "-account-file",
            AppPaths.SddAccountFile,
        ];
        if (!string.IsNullOrWhiteSpace(accountName))
        {
            arguments.Add("-username");
            arguments.Add(accountName);
        }

        if (useOnline)
        {
            arguments.Add("-online");
            arguments.Add("-remember-password");
        }

        AppendProxyArguments(arguments);

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromSeconds(_network.TimeoutSeconds));

        ExecutableOutcome outcome;
        try
        {
            outcome = await _runner.RunAsync(
                new ExecutableCommand(toolPath, arguments, null, LogOutput: false),
                null,
                timeout.Token
            );
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("查询登录状态超时（{Seconds} 秒）", _network.TimeoutSeconds);
            return new SddAuthStatus(false, false, null);
        }

        SddAuthStatus status = ParseAuthStatus(outcome);
        if (useOnline && status.Checked)
        {
            _cachedStatus = status;
            _cachedAt = DateTimeOffset.UtcNow;
        }

        return status;
    }

    private SddAuthStatus? TryGetCachedStatus()
    {
        int seconds = _network.AuthCacheSeconds;
        if (
            seconds <= 0
            || _cachedStatus is null
            || DateTimeOffset.UtcNow - _cachedAt >= TimeSpan.FromSeconds(seconds)
        )
        {
            return null;
        }

        return _cachedStatus;
    }

    private static SddAuthStatus ParseAuthStatus(ExecutableOutcome outcome)
    {
        if (outcome.ExitCode != 0)
        {
            string? code = FindFailure(outcome)?.Code;
            bool authFailure = code is SddErrorCode.AuthRequired or SddErrorCode.AuthFailed;
            return authFailure
                ? new SddAuthStatus(true, false, null)
                : new SddAuthStatus(false, false, null);
        }

        foreach (SddEvent item in ParseEvents(outcome.OutputLines))
        {
            if (item.Name != "status")
            {
                continue;
            }

            return new SddAuthStatus(
                true,
                ReadBoolean(item.Payload, "hasCredentials"),
                ReadString(item.Payload, "account")
            );
        }

        return new SddAuthStatus(false, false, null);
    }

    public async Task<SddLoginResult> LoginWithQrAsync(
        IProgress<SddQrCode>? qr,
        CancellationToken cancellationToken = default
    )
    {
        string toolPath = _locator.Find();

        List<string> arguments =
        [
            "-login-only",
            "-qr",
            "-remember-password",
            "--json",
            "-account-file",
            AppPaths.SddAccountFile,
        ];

        AppendProxyArguments(arguments);

        IProgress<string>? lines = qr is null
            ? null
            : new Progress<string>(line =>
            {
                if (TryParseEvent(line) is { Name: "qr" } item)
                {
                    qr.Report(ReadQrCode(item.Payload));
                }
            });

        ExecutableOutcome outcome = await _runner.RunAsync(
            new ExecutableCommand(toolPath, arguments, null, LogOutput: false),
            lines,
            cancellationToken
        );

        string? accountName = null;
        SddFailure? failure = null;

        foreach (SddEvent item in ParseEvents(outcome.OutputLines))
        {
            switch (item.Name)
            {
                case "auth":
                    accountName = ReadString(item.Payload, "account");
                    break;
                case "error":
                    failure = ReadFailure(item.Payload);
                    break;
            }
        }

        if (failure is not null)
        {
            return new SddLoginResult(false, null, failure.Code, failure.Message);
        }

        if (outcome.ExitCode != 0)
        {
            return new SddLoginResult(false, null, "sdd_failed", FailureText(outcome));
        }

        if (string.IsNullOrWhiteSpace(accountName))
        {
            return new SddLoginResult(
                false,
                null,
                "sdd_failed",
                _strings.GetString("Login_AccountNameParseFailed")
            );
        }

        _logger.LogInformation("扫码登录成功 {Account}", LogRedaction.MaskAccountName(accountName));
        InvalidateAuthCache();
        return new SddLoginResult(true, accountName, null, null);
    }

    public async Task<SddLogoutResult> LogoutAsync(CancellationToken cancellationToken = default)
    {
        InvalidateAuthCache();
        string toolPath = _locator.Find();

        List<string> arguments = ["-logout", "--json", "-account-file", AppPaths.SddAccountFile];

        AppendProxyArguments(arguments);

        ExecutableOutcome outcome = await _runner.RunAsync(
            new ExecutableCommand(toolPath, arguments, null, LogOutput: false),
            null,
            cancellationToken
        );

        TryDeleteAccountFile();

        if (outcome.ExitCode != 0)
        {
            SddFailure? failure = FindFailure(outcome);
            return new SddLogoutResult(
                false,
                failure?.Code ?? "sdd_failed",
                failure?.Message ?? FailureText(outcome)
            );
        }

        return new SddLogoutResult(true, null, null);
    }

    public async Task<SddDownloadResult> DownloadAsync(
        SddDownloadRequest request,
        IProgress<SddProgress>? progress,
        IProgress<SddPrepareProgress>? prepareProgress = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(request);

        string toolPath = _locator.Find();

        List<string> arguments =
        [
            "--json",
            "-account-file",
            AppPaths.SddAccountFile,
            "-loginid",
            RandomNumberGenerator.GetInt32(1, int.MaxValue).ToString(CultureInfo.InvariantCulture),
            "-app",
            AmongUsAppId.ToString(CultureInfo.InvariantCulture),
            "-depot",
            AmongUsDepotId.ToString(CultureInfo.InvariantCulture),
            "-manifest",
            request.ManifestId.ToString(CultureInfo.InvariantCulture),
            "-dir",
            request.InstanceDirectory,
            "-config-dir",
            request.MetadataDirectory,
            "-username",
            request.AccountName,
            "-remember-password",
        ];

        AppendProxyArguments(arguments, _network.DownloadBypassProxy);

        _logger.LogInformation(
            "调用 StarDepotDownloader 下载清单 {Manifest}（账号 {Account}）",
            request.ManifestId,
            LogRedaction.MaskAccountName(request.AccountName)
        );

        void ReportProgress(SddEvent item)
        {
            if (item.Name == "prepare")
            {
                string? step = ReadString(item.Payload, "step");
                if (prepareProgress is not null && !string.IsNullOrWhiteSpace(step))
                {
                    prepareProgress.Report(
                        new SddPrepareProgress(
                            step,
                            ReadNullableUInt32(item.Payload, "depot"),
                            ReadNullableInt32(item.Payload, "attempt"),
                            ReadNullableInt32(item.Payload, "maxAttempts")
                        )
                    );
                }

                return;
            }

            if (progress is null)
            {
                return;
            }

            switch (item.Name)
            {
                case "start":
                    progress.Report(new SddProgress(0, ReadInt64(item.Payload, "totalBytes"), 0));
                    break;
                case "progress":
                    progress.Report(
                        new SddProgress(
                            ReadInt64(item.Payload, "downloaded"),
                            ReadInt64(item.Payload, "total"),
                            ReadDouble(item.Payload, "percent")
                        )
                    );
                    break;
            }
        }

        IProgress<string>? lines =
            progress is null && prepareProgress is null
                ? null
                : new Progress<string>(line =>
                {
                    if (TryParseEvent(line) is { } item)
                    {
                        ReportProgress(item);
                    }
                });

        ExecutableOutcome outcome = await _runner.RunAsync(
            new ExecutableCommand(toolPath, arguments, null),
            lines,
            cancellationToken
        );

        long? totalBytes = null;
        SddFailure? failure = null;

        foreach (SddEvent item in ParseEvents(outcome.OutputLines))
        {
            switch (item.Name)
            {
                case "start":
                    totalBytes = ReadInt64(item.Payload, "totalBytes");
                    break;
                case "error":
                    failure = ReadFailure(item.Payload);
                    break;
            }
        }

        if (failure is not null)
        {
            if (failure.Code is SddErrorCode.AuthRequired or SddErrorCode.AuthFailed)
            {
                InvalidateAuthCache();
            }

            return new SddDownloadResult(
                false,
                totalBytes,
                outcome.ExitCode,
                failure.Code,
                failure.Message
            );
        }

        if (outcome.ExitCode != 0)
        {
            return new SddDownloadResult(
                false,
                totalBytes,
                outcome.ExitCode,
                "sdd_failed",
                FailureText(outcome)
            );
        }

        return new SddDownloadResult(true, totalBytes, 0, null, null);
    }

    private void AppendProxyArguments(List<string> arguments, bool bypassDownload = false)
    {
        string value = _network.ProxyMode switch
        {
            NetworkProxyMode.System => "system",
            NetworkProxyMode.Custom when _network.IsCustomProxyConfigured =>
                $"http://{_network.ProxyHost}:{_network.ProxyPort.ToString(CultureInfo.InvariantCulture)}",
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

    private static SddQrCode ReadQrCode(JsonElement payload)
    {
        List<string> rows = [];
        if (
            payload.TryGetProperty("rows", out JsonElement rowsElement)
            && rowsElement.ValueKind == JsonValueKind.Array
        )
        {
            foreach (JsonElement row in rowsElement.EnumerateArray())
            {
                if (row.ValueKind == JsonValueKind.String && row.GetString() is { } text)
                {
                    rows.Add(text);
                }
            }
        }

        int size = (int)ReadInt64(payload, "size");
        return new SddQrCode(size > 0 ? size : rows.Count, rows);
    }

    private static SddFailure? FindFailure(ExecutableOutcome outcome)
    {
        foreach (SddEvent item in ParseEvents(outcome.OutputLines))
        {
            if (item.Name == "error")
            {
                return ReadFailure(item.Payload);
            }
        }

        return null;
    }

    private static SddFailure ReadFailure(JsonElement payload) =>
        new(
            ReadString(payload, "code") ?? "sdd_failed",
            ReadString(payload, "message") ?? string.Empty
        );

    private static string FailureText(ExecutableOutcome outcome)
    {
        string? line =
            outcome.ErrorLines.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))
            ?? outcome.OutputLines.LastOrDefault(l => !string.IsNullOrWhiteSpace(l));
        return line ?? $"StarDepotDownloader 退出码 {outcome.ExitCode}";
    }

    private static List<SddEvent> ParseEvents(IReadOnlyList<string> lines)
    {
        List<SddEvent> events = [];
        foreach (string line in lines)
        {
            if (TryParseEvent(line) is { } item)
            {
                events.Add(item);
            }
        }

        return events;
    }

    private static SddEvent? TryParseEvent(string line)
    {
        if (line.Length == 0 || line[0] != '{')
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(line);
            JsonElement root = document.RootElement;
            if (
                root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("event", out JsonElement nameElement)
                || nameElement.ValueKind != JsonValueKind.String
                || nameElement.GetString() is not { } name
            )
            {
                return null;
            }

            return new SddEvent(name, root.Clone());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool ReadBoolean(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out JsonElement element)
        && element.ValueKind is JsonValueKind.True or JsonValueKind.False
        && element.GetBoolean();

    private static long ReadInt64(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out JsonElement element)
        && element.ValueKind == JsonValueKind.Number
        && element.TryGetInt64(out long value)
            ? value
            : 0;

    private static double ReadDouble(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out JsonElement element)
        && element.ValueKind == JsonValueKind.Number
            ? element.GetDouble()
            : 0;

    private static int? ReadNullableInt32(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out JsonElement element)
        && element.ValueKind == JsonValueKind.Number
        && element.TryGetInt32(out int value)
            ? value
            : null;

    private static uint? ReadNullableUInt32(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out JsonElement element)
        && element.ValueKind == JsonValueKind.Number
        && element.TryGetUInt32(out uint value)
            ? value
            : null;

    private static string? ReadString(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out JsonElement element)
        && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;

    private static void TryDeleteAccountFile()
    {
        try
        {
            if (File.Exists(AppPaths.SddAccountFile))
            {
                File.Delete(AppPaths.SddAccountFile);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private sealed record SddEvent(string Name, JsonElement Payload);

    private sealed record SddFailure(string Code, string Message);
}
