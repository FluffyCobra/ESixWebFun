using System.Text.Json;
using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixBot.Infrastructure.Options;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace ESixBot.Infrastructure.Persistence;

public sealed class SqliteProcessedDayPostRepository : IProcessedDayPostRepository
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly string _databasePath;
    private readonly int _schemaVersion;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public SqliteProcessedDayPostRepository(IOptions<WordCloudStorageOptions> options)
    {
        var storageOptions = options.Value;
        _databasePath = ResolveDatabasePath(storageOptions.DatabasePath);
        _schemaVersion = storageOptions.SchemaVersion;
    }

    public async Task<ProcessedDayPosts?> GetByDateAsync(DateOnly targetDate, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT posts_json, posts_count, cached_at_utc, schema_version
            FROM processed_day_posts
            WHERE target_date = $targetDate
            """;
        command.Parameters.AddWithValue("$targetDate", targetDate.ToString("yyyy-MM-dd"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        var postsJson = reader.GetString(0);
        var posts = JsonSerializer.Deserialize<IReadOnlyList<ESixSharp.Domain.Entities.Post>>(postsJson, JsonSerializerOptions) ?? [];

        return new ProcessedDayPosts
        {
            TargetDate = targetDate,
            Posts = posts,
            PostsCount = reader.GetInt32(1),
            CachedAtUtc = DateTime.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
            SchemaVersion = reader.GetInt32(3)
        };
    }

    public async Task SaveAsync(ProcessedDayPosts snapshot, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO processed_day_posts (target_date, posts_json, posts_count, cached_at_utc, schema_version)
            VALUES ($targetDate, $postsJson, $postsCount, $cachedAtUtc, $schemaVersion)
            ON CONFLICT(target_date) DO UPDATE SET
                posts_json = excluded.posts_json,
                posts_count = excluded.posts_count,
                cached_at_utc = excluded.cached_at_utc,
                schema_version = excluded.schema_version
            """;
        command.Parameters.AddWithValue("$targetDate", snapshot.TargetDate.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$postsJson", JsonSerializer.Serialize(snapshot.Posts, JsonSerializerOptions));
        command.Parameters.AddWithValue("$postsCount", snapshot.PostsCount);
        command.Parameters.AddWithValue("$cachedAtUtc", snapshot.CachedAtUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$schemaVersion", snapshot.SchemaVersion == 0 ? _schemaVersion : snapshot.SchemaVersion);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
            return;

        await _initializationLock.WaitAsync(cancellationToken);

        try
        {
            if (_initialized)
                return;

            var directory = Path.GetDirectoryName(_databasePath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            await using var connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS processed_day_posts (
                    target_date TEXT PRIMARY KEY,
                    posts_json TEXT NOT NULL,
                    posts_count INTEGER NOT NULL,
                    cached_at_utc TEXT NOT NULL,
                    schema_version INTEGER NOT NULL
                );
                """;

            await command.ExecuteNonQueryAsync(cancellationToken);
            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private SqliteConnection CreateConnection()
    {
        return new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString());
    }

    private static string ResolveDatabasePath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
            return configuredPath;

        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath));
    }
}