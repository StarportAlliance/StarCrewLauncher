using System.Text.Json;
using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal sealed class LauncherSettingsStore : ILauncherSettingsStore
{
    private readonly string _filePath;
    private readonly ILogger<LauncherSettingsStore> _logger;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public LauncherSettingsStore(string filePath, ILogger<LauncherSettingsStore> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(logger);
        _filePath = filePath;
        _logger = logger;
    }

    public LauncherSettings Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return LauncherSettings.Empty;
            }

            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<LauncherSettings>(json, Options)
                ?? LauncherSettings.Empty;
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(ex, "设置文件 {Path} 解析失败，已备份并回退为空设置", _filePath);
            TryBackupCorruptFile();
            return LauncherSettings.Empty;
        }
    }

    public bool Save(LauncherSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, Options));
            File.Move(tempPath, _filePath, overwrite: true);
            _logger.LogDebug("启动器设置已保存");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "写入设置文件 {Path} 失败", _filePath);
            return false;
        }
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            File.Move(_filePath, _filePath + ".bak", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogDebug(ex, "备份损坏的设置文件失败");
        }
    }
}
