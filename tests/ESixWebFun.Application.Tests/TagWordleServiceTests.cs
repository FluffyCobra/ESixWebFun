using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using ESixSharp.Domain.Interfaces;
using ESixWebFun.Application.Services;
using ESixWebFun.Domain.Entities;
using Moq;

namespace ESixWebFun.Application.Tests;

public sealed class TagWordleServiceTests
{
    [Fact]
    public async Task SubmitGuess_CorrectGuess_ReturnsWonPhase()
    {
        var service = CreateService();
        var game = new TagWordleGame
        {
            AnswerTag = "blue_fox",
            MaxAttempts = 5,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = ApiSiteVariant.Safe
        };

        var updated = await service.SubmitGuessAsync(game, "blue_fox");

        Assert.Equal(TagWordlePhase.Won, updated.Phase);
        Assert.Single(updated.Attempts);
        Assert.Equal(8, updated.Attempts[0].LetterResults.Count);
        Assert.All(updated.Attempts[0].LetterResults, result => Assert.Equal(LetterResult.Correct, result));
    }

    [Fact]
    public async Task SubmitGuess_WrongGuess_IncrementsAttempts()
    {
        var service = CreateService(postResults: [CreatePost(12)]);
        var game = new TagWordleGame
        {
            AnswerTag = "blue_fox",
            MaxAttempts = 5,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = ApiSiteVariant.Safe
        };

        var updated = await service.SubmitGuessAsync(game, "zzzz_zzz");

        Assert.Equal(TagWordlePhase.Playing, updated.Phase);
        Assert.Single(updated.Attempts);
        Assert.Single(updated.RevealedPosts);
        Assert.Equal(12, updated.RevealedPosts[0].Id);
    }

    [Fact]
    public async Task SubmitGuess_MaxAttemptsReached_ReturnsLostPhase()
    {
        var postSearch = new Mock<IPostSearchService>();
        var service = CreateService(postSearch: postSearch);
        var game = new TagWordleGame
        {
            AnswerTag = "blue_fox",
            MaxAttempts = 5,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = ApiSiteVariant.Safe,
            Attempts =
            [
                new TagWordleAttempt(),
                new TagWordleAttempt(),
                new TagWordleAttempt(),
                new TagWordleAttempt()
            ]
        };

        var updated = await service.SubmitGuessAsync(game, "zzzz_zzz");

        Assert.Equal(TagWordlePhase.Lost, updated.Phase);
        Assert.Equal(5, updated.Attempts.Count);
        postSearch.Verify(
            service => service.SearchPostsAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<ApiSiteVariant>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SubmitGuess_WithSeparator_RequiresSeparatorInGuess()
    {
        var service = CreateService();
        var game = new TagWordleGame
        {
            AnswerTag = "red_fox",
            MaxAttempts = 5,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = ApiSiteVariant.Safe
        };

        var updated = await service.SubmitGuessAsync(game, "redfox");

        Assert.Equal(TagWordlePhase.Playing, updated.Phase);
        Assert.Single(updated.Attempts);
        Assert.Equal(7, updated.Attempts[0].LetterResults.Count);
        Assert.Equal(LetterResult.NotInTag, updated.Attempts[0].LetterResults[^1]);
    }

    [Fact]
    public async Task SubmitGuess_PartialCorrect_ReturnsCorrectLetterResults()
    {
        var service = CreateService();
        var game = new TagWordleGame
        {
            AnswerTag = "ab_cd",
            MaxAttempts = 5,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = ApiSiteVariant.Safe
        };

        var updated = await service.SubmitGuessAsync(game, "ac_bd");

        Assert.Equal(TagWordlePhase.Playing, updated.Phase);
        Assert.Single(updated.Attempts);
        Assert.Equal(
            [LetterResult.Correct, LetterResult.WrongPosition, LetterResult.Correct, LetterResult.WrongPosition, LetterResult.Correct],
            updated.Attempts[0].LetterResults);
    }

    [Fact]
    public async Task StartGame_IgnoresTagsWithSpecialCharacters()
    {
        var service = CreateService(
            tagResults:
            [
                new Tag { Name = "cafe\u0301", PostCount = 10_000 },
                new Tag { Name = "fox'quote", PostCount = 10_000 },
                new Tag { Name = "blue_fox", PostCount = 10_000 }
            ],
            postResults: [CreatePost(12)]);

        var game = await service.StartGameAsync(ApiSiteVariant.Safe);

        Assert.Equal("blue_fox", game.AnswerTag);
    }

    [Fact]
    public async Task SubmitGuess_DoesNotAddRepeatedPost()
    {
        var repeatedPost = CreatePost(77);
        var service = CreateService(postResults: [repeatedPost]);
        var game = new TagWordleGame
        {
            AnswerTag = "blue_fox",
            MaxAttempts = 5,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = ApiSiteVariant.Safe,
            RevealedPosts = [new PostSummary { Id = 77 }]
        };

        var updated = await service.SubmitGuessAsync(game, "zzzz_zzz");

        Assert.Single(updated.RevealedPosts);
        Assert.Equal(77, updated.RevealedPosts[0].Id);
    }

    private static TagWordleService CreateService(
        IReadOnlyList<Post>? postResults = null,
        IReadOnlyList<Tag>? tagResults = null,
        Mock<IPostSearchService>? postSearch = null)
    {
        var tagSearch = new Mock<ITagSearchService>();
        tagSearch
            .Setup(service => service.SearchTagsAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<TagCategory?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(tagResults ?? [new Tag { Name = "blue_fox", PostCount = 10_000 }]);

        postSearch ??= new Mock<IPostSearchService>();
        postSearch
            .Setup(service => service.SearchPostsAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<ApiSiteVariant>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(postResults ?? []);

        return new TagWordleService(tagSearch.Object, postSearch.Object);
    }

    private static Post CreatePost(int id)
    {
        return new Post
        {
            Id = id,
            ImageUrl = $"https://example.test/{id}-preview.jpg",
            OriginalImageUrl = $"https://example.test/{id}.jpg",
            FileExtension = "jpg",
            MediaKind = MediaKind.Image,
            Rating = Rating.Safe,
            Tags = new PostTags
            {
                General =
                [
                    "blue_fox", "tag_1", "tag_2", "tag_3", "tag_4", "tag_5",
                    "tag_6", "tag_7", "tag_8", "tag_9", "tag_10", "tag_11",
                    "tag_12", "tag_13", "tag_14", "tag_15", "tag_16", "tag_17",
                    "tag_18", "tag_19", "tag_20", "tag_21", "tag_22", "tag_23",
                    "tag_24", "tag_25", "tag_26", "tag_27", "tag_28", "tag_29",
                    "tag_30"
                ]
            }
        };
    }
}
