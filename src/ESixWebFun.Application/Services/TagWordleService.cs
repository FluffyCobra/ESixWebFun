using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using ESixSharp.Domain.Interfaces;
using ESixWebFun.Domain.Entities;
using ESixWebFun.Domain.Interfaces;

namespace ESixWebFun.Application.Services;

public sealed class TagWordleService : ITagWordleService
{
    private const int MaxAttempts = 5;
    private const int MinPostCount = 500;
    private const int MaxTagPage = 15;
    private const int MinTagsPerPost = 30;
    private const int MaxGameStartAttempts = 20;

    private readonly ITagSearchService _tagSearchService;
    private readonly IPostSearchService _postSearchService;
    private static readonly HashSet<char> AllowedTagChars =
        [.. "abcdefghijklmnopqrstuvwxyz0123456789_"];

    public TagWordleService(ITagSearchService tagSearchService, IPostSearchService postSearchService)
    {
        _tagSearchService = tagSearchService;
        _postSearchService = postSearchService;
    }

    public async Task<TagWordleGame> StartGameAsync(ApiSiteVariant apiSiteVariant, CancellationToken cancellationToken = default)
    {
        Tag? tag = null;
        Post? post = null;

        for (var attempt = 0; attempt < MaxGameStartAttempts; attempt++)
        {
            tag = await GetRandomTagAsync(tag?.Name, cancellationToken);
            post = await GetSamplePostAsync(
                tag.Name,
                apiSiteVariant,
                excludedPostIds: new HashSet<int>(),
                cancellationToken: cancellationToken);

            if (post is not null)
                break;
        }

        if (tag is null || post is null)
            throw new InvalidOperationException("Could not find a valid starting tag with a suitable post.");

        var game = new TagWordleGame
        {
            AnswerTag = tag.Name,
            MaxAttempts = MaxAttempts,
            Phase = TagWordlePhase.Playing,
            ApiSiteVariant = apiSiteVariant
        };

        game.RevealedPosts.Add(MapPostSummary(post));

        return game;
    }

    public async Task<TagWordleGame> SubmitGuessAsync(TagWordleGame game, string guess, CancellationToken cancellationToken = default)
    {
        if (game.Phase != TagWordlePhase.Playing)
            return game;

        var attempt = EvaluateGuess(game.AnswerTag, guess);
        game.Attempts.Add(attempt);

        var isCorrect = attempt.LetterResults.All(r => r == LetterResult.Correct);

        if (isCorrect)
        {
            game.Phase = TagWordlePhase.Won;
            return game;
        }

        if (game.Attempts.Count >= game.MaxAttempts)
        {
            game.Phase = TagWordlePhase.Lost;
            return game;
        }

        // Load a new random post for the next hint, excluding already revealed posts.
        var excludedPostIds = game.RevealedPosts.Select(post => post.Id).ToHashSet();
        var post = await GetSamplePostAsync(game.AnswerTag, game.ApiSiteVariant, excludedPostIds, cancellationToken);
        if (post is not null)
            game.RevealedPosts.Add(MapPostSummary(post));

        return game;
    }

    private static TagWordleAttempt EvaluateGuess(string answer, string guess)
    {
        var answerLetters = answer.ToCharArray();
        var guessLetters = guess.ToCharArray();

        var length = answerLetters.Length;
        var results = new LetterResult[length];

        // Track which answer positions are "used" to avoid double-counting
        var answerUsed = new bool[length];
        var guessUsed = new bool[length];

        // Pass 1: mark Correct
        for (var i = 0; i < length; i++)
        {
            if (i >= guessLetters.Length) break;
            if (char.ToLowerInvariant(guessLetters[i]) == char.ToLowerInvariant(answerLetters[i]))
            {
                results[i] = LetterResult.Correct;
                answerUsed[i] = true;
                guessUsed[i] = true;
            }
        }

        // Pass 2: mark WrongPosition / NotInTag
        for (var i = 0; i < length; i++)
        {
            if (i >= guessLetters.Length)
            {
                results[i] = LetterResult.NotInTag;
                continue;
            }
            if (guessUsed[i]) continue;

            var found = false;
            for (var j = 0; j < length; j++)
            {
                if (answerUsed[j]) continue;
                if (char.ToLowerInvariant(guessLetters[i]) == char.ToLowerInvariant(answerLetters[j]))
                {
                    results[i] = LetterResult.WrongPosition;
                    answerUsed[j] = true;
                    found = true;
                    break;
                }
            }

            if (!found)
                results[i] = LetterResult.NotInTag;
        }

        return new TagWordleAttempt
        {
            GuessedText = guess,
            LetterResults = results
        };
    }

    private async Task<Tag> GetRandomTagAsync(string? excludeName, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var page = Random.Shared.Next(1, MaxTagPage + 1);
            var tags = await _tagSearchService.SearchTagsAsync("*", "count", null, 75, page, cancellationToken);

            var candidates = tags
                .Where(t => t.PostCount >= MinPostCount && t.Name != excludeName)
                .Where(t => IsAllowedTag(t.Name))
                .ToList();

            if (candidates.Count > 0)
                return candidates[Random.Shared.Next(candidates.Count)];
        }

        throw new InvalidOperationException("Could not find a suitable random tag after multiple attempts.");
    }

    private static bool IsAllowedTag(string? tagName)
    {
        if (string.IsNullOrWhiteSpace(tagName))
            return false;

        return tagName
            .Select(char.ToLowerInvariant)
            .All(ch => AllowedTagChars.Contains(ch));
    }

    private async Task<Post?> GetSamplePostAsync(
        string tagName,
        ApiSiteVariant variant,
        ISet<int> excludedPostIds,
        CancellationToken cancellationToken)
    {
        try
        {
            var posts = await _postSearchService.SearchPostsAsync(
                $"{tagName} order:random",
                limit: 30,
                page: 1,
                apiSiteVariant: variant,
                cancellationToken: cancellationToken);

            var candidates = posts
                .Where(post => !excludedPostIds.Contains(post.Id))
                .Where(post => post.Tags.GetAllTags().Distinct(StringComparer.OrdinalIgnoreCase).Count() >= MinTagsPerPost)
                .ToList();

            if (candidates.Count == 0)
                return null;

            return candidates[Random.Shared.Next(candidates.Count)];
        }
        catch
        {
            return null;
        }
    }

    private static PostSummary MapPostSummary(Post post)
    {
        return new PostSummary
        {
            Id = post.Id,
            ImageUrl = post.ImageUrl,
            OriginalImageUrl = post.OriginalImageUrl,
            FileExtension = post.FileExtension,
            MediaKind = post.MediaKind,
            Rating = post.Rating,
            Tags = post.Tags.GetAllTags().ToList(),
            TagGroups = BuildTagGroups(post.Tags)
        };
    }

    private static List<PostTagGroup> BuildTagGroups(PostTags tags)
    {
        return new[]
        {
            CreateGroup("artist", "Artists", tags.Artist),
            CreateGroup("copyright", "Copyrights", tags.Copyright),
            CreateGroup("character", "Characters", tags.Character),
            CreateGroup("species", "Species", tags.Species),
            CreateGroup("general", "General", tags.General),
            CreateGroup("meta", "Meta", tags.Meta),
            CreateGroup("lore", "Lore", tags.Lore),
            CreateGroup("invalid", "Invalid", tags.Invalid)
        }
        .Where(g => g.Tags.Count > 0)
        .ToList();
    }

    private static PostTagGroup CreateGroup(string key, string label, IEnumerable<string> tags)
    {
        return new PostTagGroup
        {
            CategoryKey = key,
            CategoryLabel = label,
            Tags = tags.OrderBy(t => t, StringComparer.OrdinalIgnoreCase).ToList()
        };
    }
}
