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
                HtmlContent = "<html></html>",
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
        wordCloudGen.Setup(x => x.GenerateHtmlAsync(It.IsAny<IEnumerable<WordCloudItem>>(), It.IsAny<WordCloudOptions>()))
            .ReturnsAsync("<html>cloud</html>");

        var service = new WordCloudGenerationService(postService.Object, tagAggregator.Object, wordCloudGen.Object);
        var result = await service.GenerateAsync(new DateOnly(2026, 4, 8));

        Assert.Equal(4, result.TotalTags);
        Assert.Equal(2, result.PostsAnalyzed);
        Assert.NotEmpty(result.ImageData);
        Assert.Contains("cloud", result.HtmlContent);
    }
}
