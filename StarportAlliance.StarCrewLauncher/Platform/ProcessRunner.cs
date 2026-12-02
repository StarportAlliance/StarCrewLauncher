using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Platform.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal sealed class ProcessRunner
{
    private const int FailureTailLines = 100;

    private readonly AppStrings _strings;
    private readonly ILogger<ProcessRunner> _logger;

    public ProcessRunner(AppStrings strings, ILogger<ProcessRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        _strings = strings;
        _logger = logger;
    }

    public async Task<ExecutableOutcome> RunAsync(
        ExecutableCommand command,
        IProgress<string>? output = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();

        string program = Path.GetFileName(command.FilePath);
        _logger.LogInformation("启动外部程序 {Program}", program);

        using Process process = new();
        process.StartInfo.FileName = command.FilePath;
        foreach (string argument in command.Arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        process.StartInfo.RedirectStandardOutput = true;
        process.StartInfo.RedirectStandardError = true;
        process.StartInfo.StandardOutputEncoding = Encoding.UTF8;
        process.StartInfo.StandardErrorEncoding = Encoding.UTF8;
        process.StartInfo.CreateNoWindow = true;
        process.StartInfo.UseShellExecute = false;
        if (command.StandardInput is not null)
        {
            process.StartInfo.RedirectStandardInput = true;
        }

        List<string> outputLines = [];
        List<string> errorLines = [];
        object syncRoot = new();

        async Task PumpAsync(StreamReader reader, bool isOutput)
        {
            try
            {
                while (await reader.ReadLineAsync(cancellationToken) is { } line)
                {
                    lock (syncRoot)
                    {
                        (isOutput ? outputLines : errorLines).Add(line);
                    }

                    if (isOutput)
                    {
                        output?.Report(line);
                    }

                    if (command.LogOutput && _logger.IsEnabled(LogLevel.Trace))
                    {
                        _logger.LogTrace("{Output}", LogRedaction.Scrub(line));
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (IOException) { }
        }

        try
        {
            if (!process.Start())
            {
                _logger.LogError("外部程序 {Program} 启动失败", program);
                return new ExecutableOutcome(-1, [], [_strings.GetString("Runner_StartFailed")]);
            }

            Task outputPump = PumpAsync(process.StandardOutput, isOutput: true);
            Task errorPump = PumpAsync(process.StandardError, isOutput: false);

            if (command.StandardInput is not null)
            {
                try
                {
                    await process.StandardInput.WriteAsync(
                        command.StandardInput.AsMemory(),
                        cancellationToken
                    );
                    process.StandardInput.Close();
                }
                catch (ObjectDisposedException) { }
            }

            await process.WaitForExitAsync(cancellationToken);

            await Task.WhenAll(outputPump, errorPump);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException) { }

            await WaitForExitIgnoringFailureAsync(process);

            _logger.LogWarning("外部程序 {Program} 已取消", program);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "外部程序 {Program} 执行异常", program);
            return new ExecutableOutcome(-1, [], [ex.Message]);
        }

        _logger.LogInformation(
            "外部程序 {Program} 退出，代码 {ExitCode}",
            program,
            process.ExitCode
        );

        string[] capturedOutput;
        string[] capturedErrors;
        lock (syncRoot)
        {
            capturedOutput = [.. outputLines];
            capturedErrors = [.. errorLines];
        }

        if (process.ExitCode != 0 && command.LogOutput)
        {
            string tail = string.Join(
                Environment.NewLine,
                (capturedErrors.Length > 0 ? capturedErrors : capturedOutput)
                    .TakeLast(FailureTailLines)
                    .Select(LogRedaction.Scrub)
            );
            _logger.LogError("外部程序 {Program} 失败，末尾输出：{Tail}", program, tail);
        }

        return new ExecutableOutcome(process.ExitCode, capturedOutput, capturedErrors);
    }

    private static async Task WaitForExitIgnoringFailureAsync(Process process)
    {
        try
        {
            using CancellationTokenSource grace = new(TimeSpan.FromSeconds(5));
            await process.WaitForExitAsync(grace.Token);
        }
        catch (OperationCanceledException) { }
        catch (InvalidOperationException) { }
    }
}
