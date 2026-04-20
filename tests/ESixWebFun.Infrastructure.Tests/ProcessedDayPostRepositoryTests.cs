using ESixWebFun.Domain.Entities;
using ESixWebFun.Infrastructure.Options;
using ESixWebFun.Infrastructure.Persistence;
using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ESixWebFun.Infrastructure.Tests;

public class ProcessedDayPostRepositoryTests : IDisposable
{
    private readonly string _tempDirectory;

    public ProcessedDayPostRepositoryTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "esixwebfun-tests", Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public async Task SaveAsync_ThenGetByDateAsync_RoundTripsSnapshot()
    {
        var databasePath = Path.Combine(_tempDirectory, "wordcloud.db");
        var repository = CreateRepository(databasePath);
        var targetDate = new DateOnly(2026, 4, 8);

        await repository.SaveAsync(new ProcessedDayPosts
        {
            TargetDate = targetDate,
            ApiSiteVariant = ApiSiteVariant.Safe,
            Posts = new List<Post>
            {
                new()
                {
                    Id = 123,
                    ImageUrl = "https://example.com/123.jpg",
                    Tags = new PostTags
                    {
                        General = ["cat", "cute"],
                        Artist = ["artist1"]
                    }
                }
            }.AsReadOnly(),
            PostsCount = 1,
            CachedAtUtc = new DateTime(2026, 4, 8, 6, 30, 0, DateTimeKind.Utc),
            SchemaVersion = 1
        });

        var snapshot = await repository.GetByDateAsync(targetDate, ApiSiteVariant.Safe);

        Assert.NotNull(snapshot);
        Assert.Equal(targetDate, snapshot!.TargetDate);
        Assert.Equal(ApiSiteVariant.Safe, snapshot.ApiSiteVariant);
        Assert.Equal(1, snapshot.PostsCount);
        Assert.Single(snapshot.Posts);
        Assert.Equal(123, snapshot.Posts[0].Id);
        Assert.Contains("cat", snapshot.Posts[0].Tags.General);
        Assert.Contains("artist1", snapshot.Posts[0].Tags.Artist);
        Assert.Equal(DateTimeKind.Utc, snapshot.CachedAtUtc.Kind);
    }

    [Fact]
    public async Task SaveAsync_WhenDateAlreadyExists_UpdatesSnapshot()
    {
        var databasePath = Path.Combine(_tempDirectory, "wordcloud.db");
        var repository = CreateRepository(databasePath);
        var targetDate = new DateOnly(2026, 4, 8);

        await repository.SaveAsync(new ProcessedDayPosts
        {
            TargetDate = targetDate,
            ApiSiteVariant = ApiSiteVariant.Safe,
            Posts = new List<Post> { new() { Id = 1, Tags = new PostTags { General = ["cat"] } } }.AsReadOnly(),
            PostsCount = 1,
            CachedAtUtc = DateTime.UtcNow,
            SchemaVersion = 1
        });

        await repository.SaveAsync(new ProcessedDayPosts
        {
            TargetDate = targetDate,
            ApiSiteVariant = ApiSiteVariant.Safe,
            Posts = new List<Post> { new() { Id = 2, Tags = new PostTags { General = ["dog"] } } }.AsReadOnly(),
            PostsCount = 1,
            CachedAtUtc = DateTime.UtcNow,
            SchemaVersion = 1
        });

        var snapshot = await repository.GetByDateAsync(targetDate, ApiSiteVariant.Safe);

        Assert.NotNull(snapshot);
        Assert.Single(snapshot!.Posts);
        Assert.Equal(2, snapshot.Posts[0].Id);
        Assert.Contains("dog", snapshot.Posts[0].Tags.General);
    }

    [Fact]
    public async Task SaveAsync_SameDateDifferentVariant_StoresIndependentSnapshots()
    {
        var databasePath = Path.Combine(_tempDirectory, "wordcloud.db");
        var repository = CreateRepository(databasePath);
        var targetDate = new DateOnly(2026, 4, 8);

        await repository.SaveAsync(new ProcessedDayPosts
        {
            TargetDate = targetDate,
            ApiSiteVariant = ApiSiteVariant.Safe,
            Posts = new List<Post> { new() { Id = 10, Tags = new PostTags { General = ["safe"] } } }.AsReadOnly(),
            PostsCount = 1,
            CachedAtUtc = DateTime.UtcNow,
            SchemaVersion = 1
        });

        await repository.SaveAsync(new ProcessedDayPosts
        {
            TargetDate = targetDate,
            ApiSiteVariant = ApiSiteVariant.UnsafeNsfw,
            Posts = new List<Post> { new() { Id = 20, Tags = new PostTags { General = ["unsafe"] } } }.AsReadOnly(),
            PostsCount = 1,
            CachedAtUtc = DateTime.UtcNow,
            SchemaVersion = 1
        });

        var safeSnapshot = await repository.GetByDateAsync(targetDate, ApiSiteVariant.Safe);
        var unsafeSnapshot = await repository.GetByDateAsync(targetDate, ApiSiteVariant.UnsafeNsfw);

        Assert.NotNull(safeSnapshot);
        Assert.NotNull(unsafeSnapshot);
        Assert.Equal(10, safeSnapshot!.Posts.Single().Id);
        Assert.Equal(20, unsafeSnapshot!.Posts.Single().Id);
    }

    private static SqliteProcessedDayPostRepository CreateRepository(string databasePath)
    {
        return new SqliteProcessedDayPostRepository(Microsoft.Extensions.Options.Options.Create(new WordCloudStorageOptions
        {
            DatabasePath = databasePath,
            SchemaVersion = 1
        }));
    }

    public void Dispose()
    {
        if (!Directory.Exists(_tempDirectory))
            return;

        try
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}