using ESixBot.Application.Services;
using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using ESixSharp.Domain.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WordCloudNet.Domain.Interfaces;
using WordCloudNet.Domain.Models;

namespace ESixBot.Application.Tests;

public class BotOrchestratorTests
{
    [Fact]
    public async Task ExecuteAsync_SuccessfulRun_ReturnsBotJob()
    {
        var wordCloudService = new Mock<IWordCloudGenerationService>();
        wordCloudService.Setup(x => x.GenerateForDateAsync(It.IsAny<DateOnly>(), ApiSiteVariant.Safe, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WordCloudResult
            {
                ImageData = [1, 2, 3],
                SvgContent = "<svg></svg>",
                TotalTags = 100,
                PostsAnalyzed = 50,
                TargetDate = new DateOnly(2026, 4, 8)
            });

        var twitterService = new Mock<ITwitterPostingService>();
        twitterService.Setup(x => x.PostWordCloudAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("tweet-123");

        var orchestrator = new BotOrchestrator(wordCloudService.Object, twitterService.Object);
        var job = await orchestrator.ExecuteAsync(new DateOnly(2026, 4, 8));

        Assert.True(job.Success);
        Assert.Equal("tweet-123", job.TweetId);
        Assert.Equal(100, job.TagsCollected);
        Assert.Equal(50, job.PostsProcessed);
        Assert.NotNull(job.CompletedAt);
    }

    [Fact]
    public async Task ExecuteAsync_WordCloudFails_SetsErrorMessage()
    {
        var wordCloudService = new Mock<IWordCloudGenerationService>();
        wordCloudService.Setup(x => x.GenerateForDateAsync(It.IsAny<DateOnly>(), ApiSiteVariant.Safe, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("API error"));

        var twitterService = new Mock<ITwitterPostingService>();

        var orchestrator = new BotOrchestrator(wordCloudService.Object, twitterService.Object);
        var job = await orchestrator.ExecuteAsync(new DateOnly(2026, 4, 8));

        Assert.False(job.Success);
        Assert.Equal("API error", job.ErrorMessage);
    }
}

public class WordCloudGenerationServiceTests
{
    private static readonly NullLogger<WordCloudGenerationService> Logger = NullLogger<WordCloudGenerationService>.Instance;

    [Fact]
    public async Task GenerateForDateAsync_ReturnsResult()
    {
        var postService = new Mock<IPostSearchService>();
        var processedDayRepository = new Mock<IProcessedDayPostRepository>();
        processedDayRepository.Setup(x => x.GetByDateAsync(It.IsAny<DateOnly>(), It.IsAny<ApiSiteVariant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProcessedDayPosts?)null);
        postService.Setup(x => x.SearchAllPostsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<ApiSiteVariant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Post>
            {
                new() { Tags = new PostTags { General = ["cat", "cute"], Artist = ["artist1"] } },
                new() { Tags = new PostTags { General = ["cat", "fluffy"] } }
            }.AsReadOnly());

        var tagAggregator = new Mock<ITagAggregator>();
        tagAggregator.Setup(x => x.ExtractTagCounts(It.IsAny<IEnumerable<Post>>()))
            .Returns(new List<TagCount>
            {
                new() { TagName = "cat", Count = 2, Category = "general" },
                new() { TagName = "cute", Count = 1, Category = "general" },
                new() { TagName = "fluffy", Count = 1, Category = "general" },
                new() { TagName = "artist1", Count = 1, Category = "artist" }
            }.AsReadOnly());

        var wordCloudGen = new Mock<IWordCloudGenerator>();
        wordCloudGen.Setup(x => x.GenerateImageAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync(new byte[] { 1, 2, 3, 4 });
        wordCloudGen.Setup(x => x.GenerateSvgAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<svg>cloud</svg>");

        var service = new WordCloudGenerationService(postService.Object, processedDayRepository.Object, tagAggregator.Object, wordCloudGen.Object, Logger);
        var result = await service.GenerateForDateAsync(new DateOnly(2026, 4, 8));

        Assert.Equal(4, result.TotalTags);
        Assert.Equal(2, result.PostsAnalyzed);
        Assert.NotEmpty(result.ImageData);
        Assert.Contains("cloud", result.SvgContent);
        processedDayRepository.Verify(x => x.SaveAsync(It.Is<ProcessedDayPosts>(snapshot =>
            snapshot.TargetDate == new DateOnly(2026, 4, 8) &&
            snapshot.ApiSiteVariant == ApiSiteVariant.Safe &&
            snapshot.PostsCount == 2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GenerateForDateAsync_FiltersBlacklistedTagsBeforeRendering()
    {
        var postService = new Mock<IPostSearchService>();
        var processedDayRepository = new Mock<IProcessedDayPostRepository>();
        processedDayRepository.Setup(x => x.GetByDateAsync(It.IsAny<DateOnly>(), It.IsAny<ApiSiteVariant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProcessedDayPosts?)null);
        postService.Setup(x => x.SearchAllPostsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<ApiSiteVariant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Post>
            {
                new() { Tags = new PostTags { General = ["female", "dragon"] } }
            }.AsReadOnly());

        var tagAggregator = new Mock<ITagAggregator>();
        tagAggregator.Setup(x => x.ExtractTagCounts(It.IsAny<IEnumerable<Post>>()))
            .Returns(new List<TagCount>
            {
                new() { TagName = "female", Count = 12, Category = "general" },
                new() { TagName = "dragon", Count = 8, Category = "general" }
            }.AsReadOnly());

        List<WordCloudItem>? capturedItems = null;
        var wordCloudGen = new Mock<IWordCloudGenerator>();
        wordCloudGen.Setup(x => x.GenerateImageAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .Callback<IEnumerable<WordCloudItem>, WordCloudOptions>((items, _) => capturedItems = items.ToList())
            .ReturnsAsync([1, 2, 3]);
        wordCloudGen.Setup(x => x.GenerateSvgAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<svg>cloud</svg>");

        var service = new WordCloudGenerationService(postService.Object, processedDayRepository.Object, tagAggregator.Object, wordCloudGen.Object, Logger);
        var result = await service.GenerateForDateAsync(new DateOnly(2026, 4, 8));

        Assert.NotNull(capturedItems);
        Assert.Single(capturedItems!);
        Assert.Equal("dragon", capturedItems[0].Text);
        Assert.Equal(1, result.TotalTags);
    }

    [Fact]
    public async Task GenerateForDateAsync_PopulatesPostSummaries()
    {
        var postService = new Mock<IPostSearchService>();
        var processedDayRepository = new Mock<IProcessedDayPostRepository>();
        processedDayRepository.Setup(x => x.GetByDateAsync(It.IsAny<DateOnly>(), It.IsAny<ApiSiteVariant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProcessedDayPosts?)null);
        postService.Setup(x => x.SearchAllPostsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<ApiSiteVariant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Post>
            {
                new() { Id = 101, ImageUrl = "https://example.com/101.jpg", Tags = new PostTags { General = ["cat", "cute"], Artist = ["artist1"] } },
                new() { Id = 202, ImageUrl = "https://example.com/202.jpg", Tags = new PostTags { General = ["dog"], Species = ["canine"] } }
            }.AsReadOnly());

        var tagAggregator = new Mock<ITagAggregator>();
        tagAggregator.Setup(x => x.ExtractTagCounts(It.IsAny<IEnumerable<Post>>()))
            .Returns(new List<TagCount>
            {
                new() { TagName = "cat", Count = 1, Category = "general" }
            }.AsReadOnly());

        var wordCloudGen = new Mock<IWordCloudGenerator>();
        wordCloudGen.Setup(x => x.GenerateImageAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync([1, 2, 3]);
        wordCloudGen.Setup(x => x.GenerateSvgAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<svg></svg>");

        var service = new WordCloudGenerationService(postService.Object, processedDayRepository.Object, tagAggregator.Object, wordCloudGen.Object, Logger);
        var result = await service.GenerateForDateAsync(new DateOnly(2026, 4, 8));

        Assert.Equal(2, result.Posts.Count);
        Assert.Equal(101, result.Posts[0].Id);
        Assert.Equal("https://example.com/101.jpg", result.Posts[0].ImageUrl);
        Assert.Contains("cat", result.Posts[0].Tags);
        Assert.Contains("artist1", result.Posts[0].Tags);
        Assert.Equal(2, result.Posts[0].TagGroups.Count);
        Assert.Equal("Artists", result.Posts[0].TagGroups[0].CategoryLabel);
        Assert.Equal(["artist1"], result.Posts[0].TagGroups[0].Tags);
        Assert.Equal("General", result.Posts[0].TagGroups[1].CategoryLabel);
        Assert.Equal(["cat", "cute"], result.Posts[0].TagGroups[1].Tags);
        Assert.Equal(202, result.Posts[1].Id);
        Assert.Equal("https://example.com/202.jpg", result.Posts[1].ImageUrl);
        Assert.Contains("dog", result.Posts[1].Tags);
        Assert.Contains("canine", result.Posts[1].Tags);
        Assert.Equal(2, result.Posts[1].TagGroups.Count);
        Assert.Equal("Species", result.Posts[1].TagGroups[0].CategoryLabel);
        Assert.Equal(["canine"], result.Posts[1].TagGroups[0].Tags);
        Assert.Equal("General", result.Posts[1].TagGroups[1].CategoryLabel);
        Assert.Equal(["dog"], result.Posts[1].TagGroups[1].Tags);
    }

    [Fact]
    public async Task GenerateForDateAsync_UsesPersistedPostsWhenAvailable()
    {
        var targetDate = new DateOnly(2026, 4, 8);
        var persistedPosts = new List<Post>
        {
            new() { Id = 300, Tags = new PostTags { General = ["wolf"] } }
        }.AsReadOnly();

        var postService = new Mock<IPostSearchService>(MockBehavior.Strict);
        var processedDayRepository = new Mock<IProcessedDayPostRepository>();
        processedDayRepository.Setup(x => x.GetByDateAsync(targetDate, ApiSiteVariant.Safe, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessedDayPosts
            {
                TargetDate = targetDate,
                ApiSiteVariant = ApiSiteVariant.Safe,
                Posts = persistedPosts,
                PostsCount = persistedPosts.Count,
                CachedAtUtc = DateTime.UtcNow
            });

        var tagAggregator = new Mock<ITagAggregator>();
        tagAggregator.Setup(x => x.ExtractTagCounts(It.Is<IEnumerable<Post>>(posts => posts.Single().Id == 300)))
            .Returns(new List<TagCount>
            {
                new() { TagName = "wolf", Count = 1, Category = "general" }
            }.AsReadOnly());

        var wordCloudGen = new Mock<IWordCloudGenerator>();
        wordCloudGen.Setup(x => x.GenerateImageAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync([1, 2, 3]);
        wordCloudGen.Setup(x => x.GenerateSvgAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<svg></svg>");

        var service = new WordCloudGenerationService(postService.Object, processedDayRepository.Object, tagAggregator.Object, wordCloudGen.Object, Logger);
        var result = await service.GenerateForDateAsync(targetDate);

        Assert.Equal(1, result.PostsAnalyzed);
        Assert.Single(result.Posts);
        Assert.Equal(300, result.Posts[0].Id);
        processedDayRepository.Verify(x => x.SaveAsync(It.IsAny<ProcessedDayPosts>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GenerateForDateAsync_SavesFetchedPostsWhenSnapshotIsMissing()
    {
        var targetDate = new DateOnly(2026, 4, 8);
        var fetchedPosts = new List<Post>
        {
            new() { Id = 400, Tags = new PostTags { General = ["fox"] } }
        }.AsReadOnly();

        var postService = new Mock<IPostSearchService>();
        postService.Setup(x => x.SearchAllPostsAsync($"date:{targetDate:yyyy-MM-dd}", 10, ApiSiteVariant.Safe, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fetchedPosts);

        var processedDayRepository = new Mock<IProcessedDayPostRepository>();
        processedDayRepository.Setup(x => x.GetByDateAsync(targetDate, ApiSiteVariant.Safe, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProcessedDayPosts?)null);

        var tagAggregator = new Mock<ITagAggregator>();
        tagAggregator.Setup(x => x.ExtractTagCounts(It.IsAny<IEnumerable<Post>>()))
            .Returns(new List<TagCount>
            {
                new() { TagName = "fox", Count = 1, Category = "general" }
            }.AsReadOnly());

        var wordCloudGen = new Mock<IWordCloudGenerator>();
        wordCloudGen.Setup(x => x.GenerateImageAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync([1, 2, 3]);
        wordCloudGen.Setup(x => x.GenerateSvgAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<svg></svg>");

        var service = new WordCloudGenerationService(postService.Object, processedDayRepository.Object, tagAggregator.Object, wordCloudGen.Object, Logger);
        var result = await service.GenerateForDateAsync(targetDate);

        Assert.Equal(1, result.PostsAnalyzed);
        postService.Verify(x => x.SearchAllPostsAsync($"date:{targetDate:yyyy-MM-dd}", 10, ApiSiteVariant.Safe, It.IsAny<CancellationToken>()), Times.Once);
        processedDayRepository.Verify(x => x.SaveAsync(It.Is<ProcessedDayPosts>(snapshot =>
            snapshot.TargetDate == targetDate &&
            snapshot.ApiSiteVariant == ApiSiteVariant.Safe &&
            snapshot.PostsCount == 1 &&
            snapshot.Posts.Single().Id == 400), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GenerateForDateAsync_UsesSeparateCachePerApiSiteVariant()
    {
        var targetDate = new DateOnly(2026, 4, 8);
        var fetchedPosts = new List<Post>
        {
            new() { Id = 401, Tags = new PostTags { General = ["fox"] } }
        }.AsReadOnly();

        var postService = new Mock<IPostSearchService>();
        postService.Setup(x => x.SearchAllPostsAsync($"date:{targetDate:yyyy-MM-dd}", 10, ApiSiteVariant.UnsafeNsfw, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fetchedPosts);

        var processedDayRepository = new Mock<IProcessedDayPostRepository>();
        processedDayRepository.Setup(x => x.GetByDateAsync(targetDate, ApiSiteVariant.UnsafeNsfw, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProcessedDayPosts?)null);

        var tagAggregator = new Mock<ITagAggregator>();
        tagAggregator.Setup(x => x.ExtractTagCounts(It.IsAny<IEnumerable<Post>>()))
            .Returns(new List<TagCount>
            {
                new() { TagName = "fox", Count = 1, Category = "general" }
            }.AsReadOnly());

        var wordCloudGen = new Mock<IWordCloudGenerator>();
        wordCloudGen.Setup(x => x.GenerateImageAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync([1, 2, 3]);
        wordCloudGen.Setup(x => x.GenerateSvgAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<svg></svg>");

        var service = new WordCloudGenerationService(postService.Object, processedDayRepository.Object, tagAggregator.Object, wordCloudGen.Object, Logger);

        await service.GenerateForDateAsync(targetDate, ApiSiteVariant.UnsafeNsfw);

        processedDayRepository.Verify(x => x.GetByDateAsync(targetDate, ApiSiteVariant.UnsafeNsfw, It.IsAny<CancellationToken>()), Times.Exactly(2));
        processedDayRepository.Verify(x => x.SaveAsync(It.Is<ProcessedDayPosts>(snapshot =>
            snapshot.TargetDate == targetDate && snapshot.ApiSiteVariant == ApiSiteVariant.UnsafeNsfw), It.IsAny<CancellationToken>()), Times.Once);
    }
}
