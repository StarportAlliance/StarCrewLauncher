using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Features.Instances;

internal sealed class InstanceCatalog
{
    private const string NameCollation = "SCL_NOCASE";
    private const int CurrentDatabaseVersion = 1;

    private readonly string _instancesRoot;
    private readonly string _databasePath;
    private readonly ILogger<InstanceCatalog> _logger;

    public InstanceCatalog(
        string instancesRoot,
        string databasePath,
        ILogger<InstanceCatalog> logger
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instancesRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        ArgumentNullException.ThrowIfNull(logger);
        _instancesRoot = instancesRoot;
        _databasePath = databasePath;
        _logger = logger;
    }

    public void Initialize()
    {
        try
        {
            using SqliteConnection connection = OpenConnection();
            object? checkResult = ExecuteScalar(connection, null, "PRAGMA quick_check;");
            if (
                checkResult is not string checkText
                || !string.Equals(checkText, "ok", StringComparison.Ordinal)
            )
            {
                throw new InvalidOperationException(
                    $"实例数据库完整性检查未通过（{checkResult}）：{_databasePath}。原文件未被删除或重置。"
                );
            }

            long version = Convert.ToInt64(
                ExecuteScalar(connection, null, "PRAGMA user_version;"),
                CultureInfo.InvariantCulture
            );
            if (version > CurrentDatabaseVersion)
            {
                throw new InvalidOperationException(
                    $"实例数据库版本（{version}）高于当前启动器支持的版本（{CurrentDatabaseVersion}）：{_databasePath}"
                );
            }

            ExecuteNonQuery(connection, null, "PRAGMA journal_mode=WAL;");
            if (version < CurrentDatabaseVersion)
            {
                using SqliteTransaction transaction = connection.BeginTransaction();
                ExecuteNonQuery(
                    connection,
                    transaction,
                    "CREATE TABLE IF NOT EXISTS instances (id TEXT NOT NULL PRIMARY KEY, name TEXT NOT NULL, manifest_id INTEGER NOT NULL, game_version_label TEXT NOT NULL, created_at TEXT NOT NULL, last_launched_at TEXT NULL, is_favorite INTEGER NOT NULL DEFAULT 0, custom_tags TEXT NOT NULL DEFAULT '[]');"
                );
                ExecuteNonQuery(
                    connection,
                    transaction,
                    $"CREATE UNIQUE INDEX IF NOT EXISTS ix_instances_name ON instances(name COLLATE {NameCollation});"
                );
                ExecuteNonQuery(
                    connection,
                    transaction,
                    $"PRAGMA user_version = {CurrentDatabaseVersion};"
                );
                transaction.Commit();
            }
            else
            {
                ExecuteNonQuery(
                    connection,
                    null,
                    "SELECT id, name, manifest_id, game_version_label, created_at, last_launched_at, is_favorite, custom_tags FROM instances LIMIT 0;"
                );
            }
        }
        catch (SqliteException ex)
        {
            throw new InvalidOperationException(
                $"无法初始化实例数据库（{ex.Message}）：{_databasePath}。原文件未被删除或重置。",
                ex
            );
        }
    }

    public string GetInstallDirectory(Guid id) =>
        Path.Combine(_instancesRoot, InstanceLayout.FormatId(id));

    public IReadOnlyList<GameInstance> Load()
    {
        List<GameInstance> instances = [];
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, name, manifest_id, game_version_label, created_at, last_launched_at, is_favorite, custom_tags FROM instances;";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string idText = reader.GetString(0);
            if (
                !Guid.TryParseExact(idText, "D", out Guid id)
                || !string.Equals(idText, InstanceLayout.FormatId(id), StringComparison.Ordinal)
            )
            {
                _logger.LogWarning("跳过实例数据库中 Id 非法的记录：{Id}", idText);
                continue;
            }

            string name = reader.GetString(1);
            long manifestId = reader.GetInt64(2);
            string versionLabel = reader.GetString(3);
            bool createdValid = DateTimeOffset.TryParse(
                reader.GetString(4),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out DateTimeOffset createdAt
            );

            bool launchedValid = true;
            DateTimeOffset? lastLaunchedAt = null;
            if (!reader.IsDBNull(5))
            {
                launchedValid = DateTimeOffset.TryParse(
                    reader.GetString(5),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTimeOffset parsedLaunched
                );
                if (launchedValid)
                {
                    lastLaunchedAt = parsedLaunched;
                }
            }

            bool metadataValid =
                createdValid
                && launchedValid
                && manifestId > 0
                && createdAt != default
                && InstanceNaming.Validate(name) == InstanceNameIssue.None;

            bool isFavorite = reader.GetInt64(6) != 0;
            IReadOnlyList<string> customTags = ParseCustomTags(reader.GetString(7), id);

            string directory = GetInstallDirectory(id);
            InstanceState state;
            if (!metadataValid)
            {
                state = InstanceState.InvalidMetadata;
            }
            else if (!Directory.Exists(directory))
            {
                state = InstanceState.MissingDirectory;
            }
            else if (!File.Exists(Path.Combine(directory, InstanceLayout.ExecutableName)))
            {
                state = InstanceState.MissingExecutable;
            }
            else
            {
                state = InstanceState.Ready;
            }

            instances.Add(
                new GameInstance(
                    id,
                    name,
                    directory,
                    state,
                    metadataValid ? manifestId : null,
                    metadataValid ? versionLabel : null,
                    metadataValid ? createdAt : null,
                    lastLaunchedAt,
                    customTags,
                    isFavorite
                )
            );
        }

        instances.Sort(
            (left, right) =>
                left.IsFavorite != right.IsFavorite
                    ? right.IsFavorite.CompareTo(left.IsFavorite)
                    : StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name)
        );
        return instances;
    }

    public bool IsNameTaken(string name, Guid? excludeId = null)
    {
        string candidate = InstanceNaming.Normalize(name);
        if (candidate.Length == 0)
        {
            return false;
        }

        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        if (excludeId.HasValue)
        {
            command.CommandText =
                "SELECT 1 FROM instances WHERE name = $name COLLATE SCL_NOCASE AND id <> $excludeId LIMIT 1;";
        }
        else
        {
            command.CommandText =
                "SELECT 1 FROM instances WHERE name = $name COLLATE SCL_NOCASE LIMIT 1;";
        }
        command.Parameters.AddWithValue("$name", candidate);
        if (excludeId is { } id)
        {
            command.Parameters.AddWithValue("$excludeId", InstanceLayout.FormatId(id));
        }

        return command.ExecuteScalar() is not null;
    }

    public void Insert(GameInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO instances (id, name, manifest_id, game_version_label, created_at, last_launched_at, is_favorite, custom_tags) VALUES ($id, $name, $manifestId, $versionLabel, $createdAt, $lastLaunchedAt, $isFavorite, $customTags);";
        command.Parameters.AddWithValue("$id", InstanceLayout.FormatId(instance.Id));
        command.Parameters.AddWithValue("$name", instance.Name);
        command.Parameters.AddWithValue("$manifestId", instance.ManifestId ?? 0);
        command.Parameters.AddWithValue("$versionLabel", instance.GameVersionLabel ?? string.Empty);
        command.Parameters.AddWithValue(
            "$createdAt",
            (instance.CreatedAt ?? DateTimeOffset.UtcNow)
                .ToUniversalTime()
                .ToString("O", CultureInfo.InvariantCulture)
        );
        command.Parameters.AddWithValue(
            "$lastLaunchedAt",
            instance.LastLaunchedAt is { } launched
                ? launched.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
                : DBNull.Value
        );
        command.Parameters.AddWithValue("$isFavorite", instance.IsFavorite ? 1 : 0);
        command.Parameters.AddWithValue(
            "$customTags",
            JsonSerializer.Serialize(
                instance.CustomTags,
                CustomTagsJsonContext.Default.IReadOnlyListString
            )
        );
        command.ExecuteNonQuery();
    }

    public void UpdateCustomTags(GameInstance instance, IReadOnlyList<string> customTags)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(customTags);

        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE instances SET custom_tags = $customTags WHERE id = $id;";
        command.Parameters.AddWithValue(
            "$customTags",
            JsonSerializer.Serialize(customTags, CustomTagsJsonContext.Default.IReadOnlyListString)
        );
        command.Parameters.AddWithValue("$id", InstanceLayout.FormatId(instance.Id));
        command.ExecuteNonQuery();
        _logger.LogInformation(
            "实例 {Name} 的自定义标签已更新为 {CustomTags}",
            instance.Name,
            JsonSerializer.Serialize(customTags, CustomTagsJsonContext.Default.IReadOnlyListString)
        );
    }

    private List<string> ParseCustomTags(string raw, Guid id)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        try
        {
            List<string?>? parsed = JsonSerializer.Deserialize(
                raw,
                CustomTagsJsonContext.Default.ListString
            );
            return parsed is null
                ? []
                : parsed
                    .OfType<string>()
                    .Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Take(CustomTagRules.MaxCount)
                    .ToList();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "实例 {Id} 的自定义标签数据损坏，已按空标签处理", id);
            return [];
        }
    }

    public void Rename(GameInstance instance, string newName)
    {
        ArgumentNullException.ThrowIfNull(instance);

        string candidate = InstanceNaming.Normalize(newName);
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE instances SET name = $name WHERE id = $id;";
        command.Parameters.AddWithValue("$name", candidate);
        command.Parameters.AddWithValue("$id", InstanceLayout.FormatId(instance.Id));
        command.ExecuteNonQuery();
        _logger.LogInformation("实例 {OldName} 已重命名为 {NewName}", instance.Name, candidate);
    }

    public void SetFavorite(GameInstance instance, bool isFavorite)
    {
        ArgumentNullException.ThrowIfNull(instance);

        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE instances SET is_favorite = $isFavorite WHERE id = $id;";
        command.Parameters.AddWithValue("$isFavorite", isFavorite ? 1 : 0);
        command.Parameters.AddWithValue("$id", InstanceLayout.FormatId(instance.Id));
        command.ExecuteNonQuery();
        _logger.LogInformation(
            "实例 {Name} 收藏状态已更新为 {IsFavorite}",
            instance.Name,
            isFavorite
        );
    }

    public void Delete(GameInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        if (Directory.Exists(instance.InstallDirectory))
        {
            Directory.Delete(instance.InstallDirectory, recursive: true);
        }

        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM instances WHERE id = $id;";
        command.Parameters.AddWithValue("$id", InstanceLayout.FormatId(instance.Id));
        command.ExecuteNonQuery();
        _logger.LogInformation("已删除实例 {Name}（{Id}）", instance.Name, instance.Id);
    }

    public bool UpdateLastLaunched(GameInstance instance, DateTimeOffset launchedAt)
    {
        ArgumentNullException.ThrowIfNull(instance);

        try
        {
            using SqliteConnection connection = OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                "UPDATE instances SET last_launched_at = $launchedAt WHERE id = $id;";
            command.Parameters.AddWithValue(
                "$launchedAt",
                launchedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
            );
            command.Parameters.AddWithValue("$id", InstanceLayout.FormatId(instance.Id));
            command.ExecuteNonQuery();
            return true;
        }
        catch (SqliteException ex)
        {
            _logger.LogWarning(ex, "写入实例 {Name} 的启动时间失败", instance.Name);
            return false;
        }
    }

    public void CleanStaging()
    {
        string stagingRoot = Path.Combine(_instancesRoot, InstanceLayout.StagingDirectoryName);
        try
        {
            if (!Directory.Exists(stagingRoot))
            {
                return;
            }

            Directory.Delete(stagingRoot, recursive: true);
            _logger.LogInformation("已清理残留的安装暂存目录");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "清理安装暂存目录失败");
        }
    }

    private SqliteConnection OpenConnection()
    {
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = _databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        };
        SqliteConnection connection = new(builder.ConnectionString);
        try
        {
            connection.Open();
            connection.CreateCollation(NameCollation, StringComparer.OrdinalIgnoreCase.Compare);
            ExecuteNonQuery(connection, null, "PRAGMA busy_timeout=5000;");
            ExecuteNonQuery(connection, null, "PRAGMA synchronous=NORMAL;");
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static void ExecuteNonQuery(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string sql
    )
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static object? ExecuteScalar(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string sql
    )
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}

[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(List<string?>))]
internal sealed partial class CustomTagsJsonContext : JsonSerializerContext;
