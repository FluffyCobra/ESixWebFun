using System.Text.Json;
using ESixWebFun.Domain.Entities;
using ESixWebFun.Domain.Interfaces;
using ESixWebFun.Infrastructure.Options;
using ESixSharp.Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace ESixWebFun.Infrastructure.Persistence;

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

    public async Task<ProcessedDayPosts?> GetByDateAsync(DateOnly targetDate, ApiSiteVariant apiSiteVariant, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT api_site_variant, posts_json, posts_count, cached_at_utc, schema_version
            FROM processed_day_posts
            WHERE target_date = $targetDate AND api_site_variant = $apiSiteVariant
            """;
        command.Parameters.AddWithValue("$targetDate", targetDate.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$apiSiteVariant", apiSiteVariant.ToString());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        var postsJson = reader.GetString(1);
        var posts = JsonSerializer.Deserialize<IReadOnlyList<ESixSharp.Domain.Entities.Post>>(postsJson, JsonSerializerOptions) ?? [];

        return new ProcessedDayPosts
        {
            TargetDate = targetDate,
            ApiSiteVariant = Enum.Parse<ApiSiteVariant>(reader.GetString(0), ignoreCase: true),
            Posts = posts,
            PostsCount = reader.GetInt32(2),
            CachedAtUtc = DateTime.Parse(reader.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
            SchemaVersion = reader.GetInt32(4)
        };
    }

    public async Task SaveAsync(ProcessedDayPosts snapshot, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO processed_day_posts (target_date, api_site_variant, posts_json, posts_count, cached_at_utc, schema_version)
            VALUES ($targetDate, $apiSiteVariant, $postsJson, $postsCount, $cachedAtUtc, $schemaVersion)
            ON CONFLICT(target_date, api_site_variant) DO UPDATE SET
                posts_json = excluded.posts_json,
                posts_count = excluded.posts_count,
                cached_at_utc = excluded.cached_at_utc,
                schema_version = excluded.schema_version
            """;
        command.Parameters.AddWithValue("$targetDate", snapshot.TargetDate.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$apiSiteVariant", snapshot.ApiSiteVariant.ToString());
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

            await MigrateSchemaAsync(connection, cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS processed_day_posts (
                    target_date TEXT NOT NULL,
                    api_site_variant TEXT NOT NULL,
                    posts_json TEXT NOT NULL,
                    posts_count INTEGER NOT NULL,
                    cached_at_utc TEXT NOT NULL,
                    schema_version INTEGER NOT NULL,
                    PRIMARY KEY (target_date, api_site_variant)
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

    private static async Task MigrateSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var existsCommand = connection.CreateCommand();
        existsCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'processed_day_posts';";
        var tableExists = Convert.ToInt32(await existsCommand.ExecuteScalarAsync(cancellationToken)) > 0;

        if (!tableExists)
            return;

        await using var schemaCommand = connection.CreateCommand();
        schemaCommand.CommandText = "PRAGMA table_info(processed_day_posts);";

        var hasApiSiteVariantColumn = false;
        await using (var reader = await schemaCommand.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(reader.GetString(1), "api_site_variant", StringComparison.OrdinalIgnoreCase))
                {
                    hasApiSiteVariantColumn = true;
                    break;
                }
            }
        }

        if (hasApiSiteVariantColumn)
            return;

        await using var migrateCommand = connection.CreateCommand();
        migrateCommand.CommandText = """
            ALTER TABLE processed_day_posts RENAME TO processed_day_posts_legacy;

            CREATE TABLE processed_day_posts (
                target_date TEXT NOT NULL,
                api_site_variant TEXT NOT NULL,
                posts_json TEXT NOT NULL,
                posts_count INTEGER NOT NULL,
                cached_at_utc TEXT NOT NULL,
                schema_version INTEGER NOT NULL,
                PRIMARY KEY (target_date, api_site_variant)
            );

            INSERT INTO processed_day_posts (target_date, api_site_variant, posts_json, posts_count, cached_at_utc, schema_version)
            SELECT target_date, 'UnsafeNsfw', posts_json, posts_count, cached_at_utc, schema_version
            FROM processed_day_posts_legacy;

            DROP TABLE processed_day_posts_legacy;
            """;

        await migrateCommand.ExecuteNonQueryAsync(cancellationToken);
    }
}