using System.Text.Json;
using System.Text.Json.Serialization;
using StarCrewLauncher;
using StarCrewLauncher.Features.Download.Models;
using StarCrewLauncher.Shared.Services;
using StarCrewLauncher.Shared.Settings;

namespace StarCrewLauncher.Features.Download;

internal sealed class GameVersionCatalog
{
    private const string CatalogUrl = "https://asset.stcrew.app/versions.jsonc";

    private const string CacheFileName = "versions.jsonc";

    private static readonly Uri CatalogUri = new(CatalogUrl, UriKind.Absolute);

    private readonly NetworkHttpClientFactory _clients;
    private readonly string _cacheDirectory;
    private readonly VersionCacheSettings _settings;
    private readonly NetworkSettings _network;

    public GameVersionCatalog(
        VersionCacheSettings settings,
        NetworkSettings network,
        NetworkHttpClientFactory clients
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(clients);
        _clients = clients;
        _cacheDirectory = AppPaths.CacheDirectory;
        _settings = settings;
        _network = network;
    }

    public async Task<VersionCatalogLoadResult> LoadAsync(
        bool forceRefresh = false,
        CancellationToken cancellationToken = default
    )
    {
        bool cacheEnabled = _settings.MaxAgeHours > 0;
        VersionCatalogLoadResult? cached = cacheEnabled
            ? await TryReadCacheAsync(cancellationToken)
            : null;
        if (!forceRefresh && cached is not null && IsFresh(cached.WrittenAt))
        {
            return cached;
        }

        VersionCatalog? remote = await TryFetchRemoteAsync(cancellationToken);
        if (remote is not null)
        {
            return new VersionCatalogLoadResult(remote, DateTimeOffset.UtcNow);
        }

        if (cached is not null)
        {
            return cached;
        }

        throw new InvalidOperationException();
    }

    public void ClearCache()
    {
        try
        {
            string cacheFile = Path.Combine(_cacheDirectory, CacheFileName);
            File.Delete(cacheFile);
            File.Delete(cacheFile + ".tmp");
        }
        catch (Exception) { }
    }

    private bool IsFresh(DateTimeOffset writtenAt) =>
        DateTimeOffset.UtcNow - writtenAt <= TimeSpan.FromHours(_settings.MaxAgeHours);

    private async Task<VersionCatalog?> TryFetchRemoteAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromSeconds(_network.TimeoutSeconds));
        try
        {
            using HttpClient client = _clients.CreateClient();
            string json = await client.GetStringAsync(CatalogUri, timeout.Token);
            VersionCatalog? parsed = Parse(json);
            if (parsed is not null && parsed.Versions.Count > 0 && _settings.MaxAgeHours > 0)
            {
                await TryWriteCacheAsync(json, cancellationToken);
            }

            return parsed;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<VersionCatalogLoadResult?> TryReadCacheAsync(
        CancellationToken cancellationToken
    )
    {
        try
        {
            string cacheFile = Path.Combine(_cacheDirectory, CacheFileName);
            if (!File.Exists(cacheFile))
            {
                return null;
            }

            string json = await File.ReadAllTextAsync(cacheFile, cancellationToken);
            VersionCatalog? parsed = Parse(json);
            if (parsed is null)
            {
                return null;
            }

            DateTime writtenAt = File.GetLastWriteTimeUtc(cacheFile);
            return new VersionCatalogLoadResult(
                parsed,
                new DateTimeOffset(writtenAt, TimeSpan.Zero)
            );
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task TryWriteCacheAsync(string json, CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(_cacheDirectory);
            string cacheFile = Path.Combine(_cacheDirectory, CacheFileName);
            string tempFile = cacheFile + ".tmp";
            await File.WriteAllTextAsync(tempFile, json, cancellationToken);
            File.Move(tempFile, cacheFile, overwrite: true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception) { }
    }

    private static VersionCatalog? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(
                json,
                VersionCatalogJsonContext.Default.VersionCatalog
            );
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip
)]
[JsonSerializable(typeof(VersionCatalog))]
internal sealed partial class VersionCatalogJsonContext : JsonSerializerContext;
