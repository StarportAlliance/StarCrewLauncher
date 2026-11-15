namespace StarportAlliance.StarCrewLauncher.Services;

internal static class ByteFormat
{
    private const double Kilo = 1024;
    private const double Mega = Kilo * 1024;
    private const double Giga = Mega * 1024;

    public static string Describe(double bytes)
    {
        if (bytes >= Giga)
        {
            return $"{bytes / Giga:F2} GB";
        }

        if (bytes >= Mega)
        {
            return $"{bytes / Mega:F1} MB";
        }

        if (bytes >= Kilo)
        {
            return $"{bytes / Kilo:F0} KB";
        }

        return $"{bytes:F0} B";
    }

    public static string Rate(double bytesPerSecond) => $"{Describe(bytesPerSecond)}/s";
}
