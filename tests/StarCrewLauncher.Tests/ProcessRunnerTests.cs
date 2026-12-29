using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Platform.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarCrewLauncher.Tests;

internal sealed class ProcessRunnerTests
{
    private static string TestExecutablePath =>
        Environment.ProcessPath
        ?? throw new InvalidOperationException("无法获取当前测试进程的可执行文件路径。");

    private static ProcessRunner CreateRunner(ILogger<ProcessRunner>? logger = null) =>
        new(new AppStrings(), logger ?? NullLogger<ProcessRunner>.Instance);

    [Test]
    public async Task BurstOutputDoesNotLoseTrailingLines()
    {
        ProcessRunner runner = CreateRunner();
        ExecutableCommand command = new(TestExecutablePath, ["--scl-fake-child", "burst"], null);

        ExecutableOutcome outcome = await runner.RunAsync(command);

        await Assert.That(outcome.ExitCode).IsEqualTo(0);
        await Assert.That(outcome.OutputLines.Count).IsEqualTo(200);
        await Assert.That(outcome.OutputLines[0]).IsEqualTo("line-000");
        await Assert.That(outcome.OutputLines[199]).IsEqualTo("line-199");
    }

    [Test]
    public async Task StdoutAndStderrAreCapturedSeparately()
    {
        ProcessRunner runner = CreateRunner();
        ExecutableCommand command = new(TestExecutablePath, ["--scl-fake-child", "streams"], null);

        ExecutableOutcome outcome = await runner.RunAsync(command);

        await Assert.That(outcome.ExitCode).IsEqualTo(0);
        await Assert.That(outcome.OutputLines.Count).IsEqualTo(2);
        await Assert.That(outcome.OutputLines[0]).IsEqualTo("out-1");
        await Assert.That(outcome.OutputLines[1]).IsEqualTo("out-2");
        await Assert.That(outcome.ErrorLines.Count).IsEqualTo(1);
        await Assert.That(outcome.ErrorLines[0]).IsEqualTo("err-1");
    }

    [Test]
    public async Task StandardInputIsDeliveredToChild()
    {
        ProcessRunner runner = CreateRunner();
        ExecutableCommand command = new(
            TestExecutablePath,
            ["--scl-fake-child", "stdin"],
            "hello-from-parent\n"
        );

        ExecutableOutcome outcome = await runner.RunAsync(command);

        await Assert.That(outcome.ExitCode).IsEqualTo(0);
        await Assert.That(outcome.OutputLines.Count).IsEqualTo(1);
        await Assert.That(outcome.OutputLines[0]).IsEqualTo("got:hello-from-parent");
    }

    [Test]
    public async Task CancellationWhileChildRunningThrowsAndCleansUp()
    {
        ProcessRunner runner = CreateRunner();
        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(20));
        ProgressCallback progress = new(line =>
        {
            if (line == "READY")
            {
                cts.Cancel();
            }
        });
        ExecutableCommand command = new(TestExecutablePath, ["--scl-fake-child", "ready"], null);

        await Assert
            .That(() => runner.RunAsync(command, progress, cts.Token))
            .Throws<OperationCanceledException>();
        await Assert.That(cts.IsCancellationRequested).IsTrue();
    }

    [Test]
    public async Task NonZeroExitFailureTailScrubsAccountNameAndKeepsLast100Lines()
    {
        ListLogger<ProcessRunner> logger = new();
        ProcessRunner runner = CreateRunner(logger);
        ExecutableCommand command = new(
            TestExecutablePath,
            ["--scl-fake-child", "fail-auth"],
            null
        );

        ExecutableOutcome outcome = await runner.RunAsync(command);

        await Assert.That(outcome.ExitCode).IsEqualTo(7);
        await Assert.That(outcome.ErrorLines.Count).IsEqualTo(121);
        string joinedLogs = string.Join("\n", logger.ErrorMessages);
        await Assert.That(joinedLogs).DoesNotContain("SuperSecretAccount123");
        await Assert.That(joinedLogs).Contains("Sup");
        await Assert.That(joinedLogs).DoesNotContain("filler-020");
        await Assert.That(joinedLogs).Contains("filler-021");
        await Assert.That(joinedLogs).Contains("filler-119");
        await Assert.That(joinedLogs).DoesNotContain("filler-000");
    }

    [Test]
    public async Task NonZeroExitWithLogOutputDisabledDoesNotLogFailureTail()
    {
        ListLogger<ProcessRunner> logger = new();
        ProcessRunner runner = CreateRunner(logger);
        ExecutableCommand command = new(
            TestExecutablePath,
            ["--scl-fake-child", "fail-plain"],
            null,
            LogOutput: false
        );

        ExecutableOutcome outcome = await runner.RunAsync(command);

        await Assert.That(outcome.ExitCode).IsEqualTo(5);
        await Assert.That(logger.ErrorMessages.Count).IsEqualTo(0);
    }

    [Test]
    [Arguments("", "")]
    [Arguments("ab", "**")]
    [Arguments("abc", "a*c")]
    [Arguments("abcdef", "abc*ef")]
    [Arguments("SecretName", "Sec*****me")]
    public async Task MaskAccountNameHandlesLengthBoundaries(string input, string expected)
    {
        await Assert.That(LogRedaction.MaskAccountName(input)).IsEqualTo(expected);
    }

    private sealed class ProgressCallback(Action<string> onReport) : IProgress<string>
    {
        public void Report(string value) => onReport(value);
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> ErrorMessages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            _ = eventId;
            if (logLevel >= LogLevel.Error)
            {
                lock (ErrorMessages)
                {
                    ErrorMessages.Add(formatter(state, exception));
                }
            }
        }
    }
}
