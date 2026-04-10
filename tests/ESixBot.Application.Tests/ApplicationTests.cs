using ESixBot.Application.Services;
using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Interfaces;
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
        wordCloudService.Setup(x => x.GenerateAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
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
        wordCloudService.Setup(x => x.GenerateAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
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
    [Fact]
    public async Task GenerateAsync_ReturnsResult()
    {
        var postService = new Mock<IPostSearchService>();
        postService.Setup(x => x.SearchAllPostsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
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

        var service = new WordCloudGenerationService(postService.Object, tagAggregator.Object, wordCloudGen.Object);
        var result = await service.GenerateAsync(new DateOnly(2026, 4, 8));

        Assert.Equal(4, result.TotalTags);
        Assert.Equal(2, result.PostsAnalyzed);
        Assert.NotEmpty(result.ImageData);
        Assert.Contains("cloud", result.SvgContent);
    }

    [Fact]
    public async Task GenerateAsync_FiltersBlacklistedTagsBeforeRendering()
    {
        var postService = new Mock<IPostSearchService>();
        postService.Setup(x => x.SearchAllPostsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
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

        var service = new WordCloudGenerationService(postService.Object, tagAggregator.Object, wordCloudGen.Object);
        var result = await service.GenerateAsync(new DateOnly(2026, 4, 8));

        Assert.NotNull(capturedItems);
        Assert.Single(capturedItems!);
        Assert.Equal("dragon", capturedItems[0].Text);
        Assert.Equal(1, result.TotalTags);
    }

    [Fact]
    public async Task GenerateAsync_PopulatesPostSummaries()
    {
        var postService = new Mock<IPostSearchService>();
        postService.Setup(x => x.SearchAllPostsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Post>
            {
                new() { Id = 101, Tags = new PostTags { General = ["cat", "cute"], Artist = ["artist1"] } },
                new() { Id = 202, Tags = new PostTags { General = ["dog"], Species = ["canine"] } }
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

        var service = new WordCloudGenerationService(postService.Object, tagAggregator.Object, wordCloudGen.Object);
        var result = await service.GenerateAsync(new DateOnly(2026, 4, 8));

        Assert.Equal(2, result.Posts.Count);
        Assert.Equal(101, result.Posts[0].Id);
        Assert.Contains("cat", result.Posts[0].Tags);
        Assert.Contains("artist1", result.Posts[0].Tags);
        Assert.Equal(202, result.Posts[1].Id);
        Assert.Contains("dog", result.Posts[1].Tags);
        Assert.Contains("canine", result.Posts[1].Tags);
    }
}
