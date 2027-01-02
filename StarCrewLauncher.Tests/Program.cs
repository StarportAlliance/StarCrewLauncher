namespace StarCrewLauncher.Tests;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (
            args.Length >= 2
            && string.Equals(args[0], "--scl-fake-child", StringComparison.Ordinal)
        )
        {
            return await FakeChild.RunAsync(args[1]);
        }

        return await StarCrewLauncher.Tests.MicrosoftTestingPlatformApplication.RunAsync(args);
    }
}

internal static class FakeChild
{
    public static async Task<int> RunAsync(string mode)
    {
        switch (mode)
        {
            case "burst":
                for (int i = 0; i < 200; i++)
                {
                    await Console.Out.WriteLineAsync($"line-{i:D3}");
                }

                await Console.Out.FlushAsync();
                return 0;
            case "streams":
                await Console.Out.WriteLineAsync("out-1");
                await Console.Error.WriteLineAsync("err-1");
                await Console.Out.WriteLineAsync("out-2");
                await Task.WhenAll(Console.Out.FlushAsync(), Console.Error.FlushAsync());
                return 0;
            case "stdin":
                string? input = await Console.In.ReadLineAsync();
                await Console.Out.WriteLineAsync($"got:{input}");
                await Console.Out.FlushAsync();
                return 0;
            case "ready":
                await Console.Out.WriteLineAsync("READY");
                await Console.Out.FlushAsync();
                await Task.Delay(Timeout.Infinite);
                return 0;
            case "fail-auth":
                for (int i = 0; i < 120; i++)
                {
                    await Console.Error.WriteLineAsync($"filler-{i:D3}");
                }

                await Console.Error.WriteLineAsync("last -username SuperSecretAccount123 tail");
                await Console.Error.FlushAsync();
                return 7;
            case "fail-plain":
                await Console.Error.WriteLineAsync("hidden -username SecretUserName tail");
                await Console.Error.FlushAsync();
                return 5;
            default:
                return 99;
        }
    }
}
