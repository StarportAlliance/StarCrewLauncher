using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using StarCrewLauncher.Features.Instances;
using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Tests;

internal sealed class InstanceCatalogTests
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "scl-catalog-tests",
        Guid.NewGuid().ToString("N")
    );

    [After(HookType.Test)]
    public void Cleanup()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_root))
        {
            try
            {
                Directory.Delete(_root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    [Test]
    public async Task CleanStagingRemovesOnlyStagingDirectoryAndIsIdempotent()
    {
        string dbPath = Path.Combine(_root, "instances.db");
        string staging = Path.Combine(_root, InstanceLayout.StagingDirectoryName, "partial");
        string guidId = Guid.NewGuid().ToString("D").ToUpperInvariant();
        string readyDir = Path.Combine(_root, guidId);
        string unrelated = Path.Combine(_root, "notes.txt");
        Directory.CreateDirectory(staging);
        Directory.CreateDirectory(readyDir);
        await File.WriteAllTextAsync(Path.Combine(staging, "payload.bin"), "partial");
        await File.WriteAllTextAsync(unrelated, "keep");

        InstanceCatalog catalog = new(_root, dbPath, NullLogger<InstanceCatalog>.Instance);
        catalog.CleanStaging();
        catalog.CleanStaging();

        await Assert.That(Directory.Exists(staging)).IsFalse();
        await Assert
            .That(Directory.Exists(Path.Combine(_root, InstanceLayout.StagingDirectoryName)))
            .IsFalse();
        await Assert.That(Directory.Exists(readyDir)).IsTrue();
        await Assert.That(await File.ReadAllTextAsync(unrelated)).IsEqualTo("keep");
    }

    [Test]
    public async Task InitializeOnCorruptedDatabaseThrowsAndLeavesFileUnchanged()
    {
        Directory.CreateDirectory(_root);
        string dbPath = Path.Combine(_root, "instances.db");
        byte[] garbage = [1, 2, 3, 4, 5, 99, 100, 101, 0, 255, 128, 64, 32, 16, 8, 7, 6, 5];
        await File.WriteAllBytesAsync(dbPath, garbage);

        InstanceCatalog catalog = new(_root, dbPath, NullLogger<InstanceCatalog>.Instance);
        await Assert.That(() => catalog.Initialize()).Throws<InvalidOperationException>();

        SqliteConnection.ClearAllPools();
        byte[] actual;
        await using (
            FileStream readStream = new(dbPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
        )
        {
            actual = new byte[readStream.Length];
            await readStream.ReadExactlyAsync(actual);
        }

        await Assert.That(actual.SequenceEqual(garbage)).IsTrue();
    }

    [Test]
    public async Task InitializeOnNewerDatabaseVersionThrowsAndPreservesVersion()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        string dbPath = Path.Combine(_root, "instances.db");
        ExecuteSql(dbPath, "PRAGMA user_version = 99;");

        await Assert.That(() => catalog.Initialize()).Throws<InvalidOperationException>();
        object? version = ExecuteScalar(dbPath, "PRAGMA user_version;");
        await Assert
            .That(Convert.ToInt64(version, System.Globalization.CultureInfo.InvariantCulture))
            .IsEqualTo(99L);
    }

    [Test]
    public async Task InitializeFreshDatabaseIsIdempotent()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        catalog.Initialize();
        catalog.Initialize();

        await Assert.That(catalog.Load().Count).IsEqualTo(0);
    }

    [Test]
    public async Task InsertDuplicateNameOnlyDiffersByCaseRejectsSecond()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        GameInstance first = CreateInstance("MainAccount");
        catalog.Insert(first);

        SqliteException? caught = null;
        try
        {
            catalog.Insert(CreateInstance("mainaccount"));
        }
        catch (SqliteException ex)
        {
            caught = ex;
        }

        await Assert.That(caught).IsNotNull();
        await Assert.That(caught!.SqliteErrorCode).IsEqualTo(19);
        IReadOnlyList<GameInstance> loaded = catalog.Load();
        await Assert.That(loaded.Count).IsEqualTo(1);
        await Assert.That(loaded[0].Name).IsEqualTo("MainAccount");
    }

    [Test]
    public async Task IsNameTakenIsCaseInsensitiveAndRespectsExcludeId()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        GameInstance existing = CreateInstance("CrewOne");
        catalog.Insert(existing);

        await Assert.That(catalog.IsNameTaken("crewone")).IsTrue();
        await Assert.That(catalog.IsNameTaken("CREWONE", existing.Id)).IsFalse();
        await Assert.That(catalog.IsNameTaken("   ")).IsFalse();
        await Assert.That(catalog.IsNameTaken("other")).IsFalse();
    }

    [Test]
    public async Task LoadClassifiesDirectoryAndExecutableStates()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        Guid readyId = Guid.NewGuid();
        Guid missingExeId = Guid.NewGuid();
        Guid missingDirId = Guid.NewGuid();

        string readyDir = catalog.GetInstallDirectory(readyId);
        string missingExeDir = catalog.GetInstallDirectory(missingExeId);
        Directory.CreateDirectory(readyDir);
        Directory.CreateDirectory(missingExeDir);
        await File.WriteAllTextAsync(Path.Combine(readyDir, InstanceLayout.ExecutableName), "exe");

        catalog.Insert(CreateInstance("ReadyOne", readyId));
        catalog.Insert(CreateInstance("NoExeOne", missingExeId));
        catalog.Insert(CreateInstance("NoDirOne", missingDirId));

        IReadOnlyList<GameInstance> loaded = catalog.Load();
        await Assert.That(loaded.Count).IsEqualTo(3);
        await Assert.That(FindState(loaded, readyId)).IsEqualTo(InstanceState.Ready);
        await Assert
            .That(FindState(loaded, missingExeId))
            .IsEqualTo(InstanceState.MissingExecutable);
        await Assert
            .That(FindState(loaded, missingDirId))
            .IsEqualTo(InstanceState.MissingDirectory);
    }

    [Test]
    public async Task LoadSkipsRowsWithNonCanonicalUppercaseGuid()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        Guid lowerGuid = Guid.NewGuid();
        ExecuteSql(
            Path.Combine(_root, "instances.db"),
            $"INSERT INTO instances (id, name, manifest_id, game_version_label, created_at, last_launched_at, is_favorite) VALUES ('{lowerGuid.ToString("D")}', 'LowerId', 1, '1.0', '2026-01-01T00:00:00.0000000+00:00', NULL, 0);"
        );

        IReadOnlyList<GameInstance> loaded = catalog.Load();
        await Assert.That(loaded.Count).IsEqualTo(0);
    }

    [Test]
    public async Task LoadOrdersFavoritesFirstThenNameIgnoreCase()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        catalog.Insert(CreateInstance("banana", Guid.NewGuid(), isFavorite: false));
        catalog.Insert(CreateInstance("Apple", Guid.NewGuid(), isFavorite: false));
        catalog.Insert(CreateInstance("Zoo", Guid.NewGuid(), isFavorite: true));

        IReadOnlyList<GameInstance> loaded = catalog.Load();
        await Assert.That(loaded.Count).IsEqualTo(3);
        await Assert.That(loaded[0].Name).IsEqualTo("Zoo");
        await Assert.That(loaded[1].Name).IsEqualTo("Apple");
        await Assert.That(loaded[2].Name).IsEqualTo("banana");
    }

    [Test]
    public async Task DeleteRemovesRowAndDirectoryAndToleratesMissingDirectory()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        GameInstance existing = CreateInstance("ToDelete");
        Directory.CreateDirectory(catalog.GetInstallDirectory(existing.Id));
        catalog.Insert(existing);

        catalog.Delete(existing);
        await Assert.That(catalog.Load().Count).IsEqualTo(0);
        await Assert.That(Directory.Exists(catalog.GetInstallDirectory(existing.Id))).IsFalse();
        catalog.Delete(existing);
        await Assert.That(catalog.Load().Count).IsEqualTo(0);
    }

    [Test]
    public async Task UpdateLastLaunchedPersistsTimestampAndReturnsTrue()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        GameInstance existing = CreateInstance("Player");
        catalog.Insert(existing);
        DateTimeOffset stamp = new(2026, 12, 20, 10, 30, 0, TimeSpan.Zero);

        bool ok = catalog.UpdateLastLaunched(existing, stamp);

        await Assert.That(ok).IsTrue();
        await Assert.That(catalog.Load()[0].LastLaunchedAt).IsEqualTo(stamp);
    }

    [Test]
    public async Task CustomTagsPersistOrderCaseAndSpecialCharacters()
    {
        InstanceCatalog catalog = CreateInitializedCatalog();
        string[] initialTags = ["主力", "Mod", "mod", "带\"引号\"", "🚀"];
        GameInstance instance = CreateInstance("Tagged", customTags: initialTags);
        catalog.Insert(instance);

        IReadOnlyList<GameInstance> loaded = catalog.Load();
        await Assert.That(loaded[0].CustomTags.SequenceEqual(initialTags)).IsTrue();

        string[] updatedTags = ["新标签", "mod", "Mod"];
        catalog.UpdateCustomTags(loaded[0], updatedTags);

        IReadOnlyList<GameInstance> reloaded = catalog.Load();
        await Assert.That(reloaded[0].CustomTags.SequenceEqual(updatedTags)).IsTrue();
    }

    private InstanceCatalog CreateInitializedCatalog()
    {
        Directory.CreateDirectory(_root);
        InstanceCatalog catalog = new(
            _root,
            Path.Combine(_root, "instances.db"),
            NullLogger<InstanceCatalog>.Instance
        );
        catalog.Initialize();
        return catalog;
    }

    private GameInstance CreateInstance(
        string name,
        Guid? id = null,
        bool isFavorite = false,
        IReadOnlyList<string>? customTags = null
    )
    {
        Guid effectiveId = id ?? Guid.NewGuid();
        return new GameInstance(
            effectiveId,
            name,
            Path.Combine(_root, InstanceLayout.FormatId(effectiveId)),
            InstanceState.MissingDirectory,
            12345,
            "2026.1",
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            null,
            customTags ?? [],
            isFavorite
        );
    }

    private static InstanceState FindState(IReadOnlyList<GameInstance> list, Guid id) =>
        list.First(item => item.Id == id).State;

    private static void ExecuteSql(string dbPath, string sql)
    {
        using SqliteConnection connection = new($"Data Source={dbPath}");
        connection.Open();
        connection.CreateCollation("SCL_NOCASE", StringComparer.OrdinalIgnoreCase.Compare);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
        connection.Close();
    }

    private static object? ExecuteScalar(string dbPath, string sql)
    {
        using SqliteConnection connection = new($"Data Source={dbPath}");
        connection.Open();
        connection.CreateCollation("SCL_NOCASE", StringComparer.OrdinalIgnoreCase.Compare);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        object? result = command.ExecuteScalar();
        connection.Close();
        return result;
    }
}
