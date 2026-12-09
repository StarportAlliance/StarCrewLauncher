using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Shared.Services;

internal sealed class ByteFormatter
{
    private const double DecimalKilo = 1000;
    private const double BinaryKilo = 1024;

    private readonly UnitSettings _units;

    public ByteFormatter(UnitSettings units)
    {
        ArgumentNullException.ThrowIfNull(units);
        _units = units;
    }

    public string Describe(double bytes)
    {
        bool binary = _units.StorageUnit == StorageSizeUnit.Binary;
        double kilo = binary ? BinaryKilo : DecimalKilo;
        double mega = kilo * kilo;
        double giga = mega * kilo;

        if (bytes >= giga)
        {
            return $"{bytes / giga:F2} {(binary ? "GiB" : "GB")}";
        }

        if (bytes >= mega)
        {
            return $"{bytes / mega:F1} {(binary ? "MiB" : "MB")}";
        }

        if (bytes >= kilo)
        {
            return $"{bytes / kilo:F0} {(binary ? "KiB" : "KB")}";
        }

        return $"{bytes:F0} B";
    }

    public string Rate(double bytesPerSecond) =>
        _units.TransferUnit == TransferDataUnit.Bits
            ? FormatBitsRate(bytesPerSecond * 8)
            : FormatBytesRate(bytesPerSecond);

    private static string FormatBitsRate(double bitsPerSecond)
    {
        if (bitsPerSecond >= DecimalKilo * DecimalKilo * DecimalKilo)
        {
            return $"{bitsPerSecond / (DecimalKilo * DecimalKilo * DecimalKilo):F2} Gbps";
        }

        if (bitsPerSecond >= DecimalKilo * DecimalKilo)
        {
            return $"{bitsPerSecond / (DecimalKilo * DecimalKilo):F1} Mbps";
        }

        if (bitsPerSecond >= DecimalKilo)
        {
            return $"{bitsPerSecond / DecimalKilo:F0} Kbps";
        }

        return $"{bitsPerSecond:F0} bps";
    }

    private static string FormatBytesRate(double bytesPerSecond)
    {
        if (bytesPerSecond >= DecimalKilo * DecimalKilo * DecimalKilo)
        {
            return $"{bytesPerSecond / (DecimalKilo * DecimalKilo * DecimalKilo):F2} GB/s";
        }

        if (bytesPerSecond >= DecimalKilo * DecimalKilo)
        {
            return $"{bytesPerSecond / (DecimalKilo * DecimalKilo):F1} MB/s";
        }

        if (bytesPerSecond >= DecimalKilo)
        {
            return $"{bytesPerSecond / DecimalKilo:F0} KB/s";
        }

        return $"{bytesPerSecond:F0} B/s";
    }
}
