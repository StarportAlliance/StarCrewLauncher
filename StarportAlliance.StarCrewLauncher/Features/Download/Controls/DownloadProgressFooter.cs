using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Download.Controls;

internal sealed class DownloadProgressFooter
{
    private readonly AppStrings _strings;
    private readonly ByteFormatter _byteFormatter;
    private readonly TextBlock _speed;
    private readonly TextBlock _totals;
    private double _lastBytes;
    private double _startBytes;
    private long _lastMeasuredAt;
    private long _startedAt;

    internal DownloadProgressFooter(AppStrings strings, ByteFormatter byteFormatter)
    {
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(byteFormatter);
        _strings = strings;
        _byteFormatter = byteFormatter;
        _speed = new TextBlock { Text = strings.GetString("Progress_MeasuringSpeed") };
        _totals = new TextBlock { Text = strings.GetString("Progress_CheckingSize") };
        Grid grid = new() { Margin = new Thickness(0, 4, 0, 0) };
        grid.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
        );
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(_speed);
        grid.Children.Add(_totals);
        Grid.SetColumn(_totals, 1);
        Root = grid;
    }

    internal FrameworkElement Root { get; }

    internal string? Eta { get; private set; }

    internal void Apply(DownloadProgressInfo info)
    {
        if (info.TotalBytes is not long total || total <= 0)
        {
            return;
        }

        double downloaded = total * info.Percent / 100.0;
        long now = Environment.TickCount64;
        if (_lastMeasuredAt > 0 && now > _lastMeasuredAt)
        {
            double bytesPerSecond = (downloaded - _lastBytes) * 1000.0 / (now - _lastMeasuredAt);
            _speed.Text = _byteFormatter.Rate(bytesPerSecond);
        }

        _lastBytes = downloaded;
        _lastMeasuredAt = now;
        _totals.Text = _strings.Format(
            "Progress_TotalsFormat",
            _byteFormatter.Describe(downloaded),
            _byteFormatter.Describe(total)
        );

        if (_startedAt == 0)
        {
            _startBytes = downloaded;
            _startedAt = now;
        }

        Eta = null;
        long elapsed = now - _startedAt;
        double remaining = total - downloaded;
        if (elapsed >= 1000 && remaining > 0)
        {
            double averageBytesPerSecond = (downloaded - _startBytes) * 1000.0 / elapsed;
            if (averageBytesPerSecond > 0)
            {
                Eta = FormatEta(remaining / averageBytesPerSecond);
            }
        }
    }

    private string FormatEta(double seconds)
    {
        long totalSeconds = (long)Math.Ceiling(seconds);
        if (totalSeconds < 60)
        {
            return _strings.Format("Progress_EtaSecondsFormat", Math.Max(1, totalSeconds));
        }

        long totalMinutes = (totalSeconds + 59) / 60;
        if (totalMinutes < 60)
        {
            return _strings.Format("Progress_EtaMinutesFormat", totalMinutes);
        }

        return _strings.Format(
            "Progress_EtaHoursMinutesFormat",
            totalMinutes / 60,
            totalMinutes % 60
        );
    }
}
