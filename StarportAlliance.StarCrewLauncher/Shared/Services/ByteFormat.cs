namespace StarportAlliance.StarCrewLauncher.Shared.Services;

internal static class ByteFormat
{
    private const double Kilo = 1024;
    private const double Mega = Kilo * 1024;
    private const double Giga = Mega * 1024;

    public static string Describe(double bytes)
    {
        if (bytes >= Giga)
        {
            return $"{bytes / Giga:F2} GiB";
        }

        if (bytes >= Mega)
        {
            return $"{bytes / Mega:F1} MiB";
        }

        if (bytes >= Kilo)
        {
            return $"{bytes / Kilo:F0} KiB";
        }

        return $"{bytes:F0} B";
    }

    public static string Rate(double bytesPerSecond) => $"{Describe(bytesPerSecond)}/s";
}
