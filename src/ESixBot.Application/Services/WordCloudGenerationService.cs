using System.Collections.Concurrent;
using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using WordCloudNet.Domain.Interfaces;
using WordCloudNet.Domain.Models;

namespace ESixBot.Application.Services;

public class WordCloudGenerationService : IWordCloudGenerationService
{
    private static readonly ConcurrentDictionary<DateOnly, SemaphoreSlim> ProcessedDayLocks = new();

    private readonly IPostSearchService _postSearchService;
    private readonly IProcessedDayPostRepository _processedDayPostRepository;
    private readonly ITagAggregator _tagAggregator;
    private readonly IWordCloudGenerator _wordCloudGenerator;
    private readonly ILogger<WordCloudGenerationService> _logger;

    public WordCloudGenerationService(
        IPostSearchService postSearchService,
        IProcessedDayPostRepository processedDayPostRepository,
        ITagAggregator tagAggregator,
        IWordCloudGenerator wordCloudGenerator,
        ILogger<WordCloudGenerationService> logger)
    {
        _postSearchService = postSearchService;
        _processedDayPostRepository = processedDayPostRepository;
        _tagAggregator = tagAggregator;
        _wordCloudGenerator = wordCloudGenerator;
        _logger = logger;
    }

    [Obsolete("Use GenerateForDateAsync(DateOnly, CancellationToken) for date-based clouds or GenerateAsync(CancellationToken) for popular clouds.")]
    public Task<WordCloudResult> GenerateAsync(DateOnly targetDate, CancellationToken cancellationToken = default)
    {
        return GenerateForDateAsync(targetDate, cancellationToken);
    }

    public Task<WordCloudResult> GenerateAsync(CancellationToken cancellationToken = default)
    {
        return GeneratePopularAsync(cancellationToken);
    }

    public async Task<WordCloudResult> GenerateForDateAsync(DateOnly targetDate, CancellationToken cancellationToken = default)
    {
        var posts = await GetPostsForDateAsync(targetDate, cancellationToken);
        return await BuildWordCloudResultAsync(posts, targetDate, cancellationToken);
    }

    public async Task<WordCloudResult> GeneratePopularAsync(CancellationToken cancellationToken = default)
    {
        var posts = await _postSearchService.GetPopularPostsAsync(date: null, scale: "day", cancellationToken);
        return await BuildWordCloudResultAsync(posts, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken);
    }

    private async Task<WordCloudResult> BuildWordCloudResultAsync(
        IReadOnlyList<Post> posts,
        DateOnly targetDate,
        CancellationToken cancellationToken)
    {
        // Extract and count tags
        var tagCounts = _tagAggregator.ExtractTagCounts(posts);

        var visibleTagCounts = tagCounts
            .Where(tc => !WordCloudTagBlacklist.Contains(tc.TagName))
            .ToList();

        // Convert to word cloud items
        var items = visibleTagCounts.Select(tc => new WordCloudItem
        {
            Text = tc.TagName,
            Weight = tc.Count,
            Category = tc.Category
        }).ToList();

        var options = new WordCloudOptions
        {
            Width = 960,
            Height = 540, // 16:9 aspect ratio
            MaxWords = 150,
            OutputFormat = WordCloudNet.Domain.Enums.OutputFormat.Both
        };

        // Generate both PNG and HTML
        var imageData = await _wordCloudGenerator.GenerateImageAsync(items, options);
        var svgContent = await _wordCloudGenerator.GenerateSvgAsync(items, options);

        var postSummaries = posts.Select(p => new PostSummary
        {
            Id = p.Id,
            ImageUrl = p.ImageUrl,
            OriginalImageUrl = p.OriginalImageUrl,
            Tags = p.Tags.GetAllTags().ToList(),
            TagGroups = BuildTagGroups(p.Tags)
        }).ToList().AsReadOnly();

        return new WordCloudResult
        {
            ImageData = imageData,
            SvgContent = svgContent,
            TotalTags = visibleTagCounts.Count,
            PostsAnalyzed = posts.Count,
            TargetDate = targetDate,
            Posts = postSummaries
        };
    }

    private async Task<IReadOnlyList<Post>> GetPostsForDateAsync(DateOnly targetDate, CancellationToken cancellationToken)
    {
        var cachedSnapshot = await _processedDayPostRepository.GetByDateAsync(targetDate, cancellationToken);
        if (cachedSnapshot is not null)
        {
            _logger.LogInformation("Word cloud cache hit for {TargetDate} with {PostsCount} posts.", targetDate, cachedSnapshot.PostsCount);
            return cachedSnapshot.Posts;
        }

        _logger.LogInformation("Word cloud cache miss for {TargetDate}. Fetching posts from e621.", targetDate);

        var dayLock = ProcessedDayLocks.GetOrAdd(targetDate, _ => new SemaphoreSlim(1, 1));
        await dayLock.WaitAsync(cancellationToken);

        try
        {
            cachedSnapshot = await _processedDayPostRepository.GetByDateAsync(targetDate, cancellationToken);
            if (cachedSnapshot is not null)
            {
                _logger.LogInformation("Word cloud cache hit for {TargetDate} after waiting on in-flight generation.", targetDate);
                return cachedSnapshot.Posts;
            }

            var dateTag = $"date:{targetDate:yyyy-MM-dd}";
            var posts = await _postSearchService.SearchAllPostsAsync(dateTag, maxPages: 10, cancellationToken);
            var postSnapshot = posts.ToList().AsReadOnly();

            await _processedDayPostRepository.SaveAsync(new ProcessedDayPosts
            {
                TargetDate = targetDate,
                Posts = postSnapshot,
                PostsCount = postSnapshot.Count,
                CachedAtUtc = DateTime.UtcNow
            }, cancellationToken);

            _logger.LogInformation("Word cloud cache populated for {TargetDate} with {PostsCount} posts.", targetDate, postSnapshot.Count);

            return postSnapshot;
        }
        finally
        {
            dayLock.Release();
        }
    }

    private static List<PostTagGroup> BuildTagGroups(PostTags tags)
    {
        return new[]
        {
            CreateTagGroup("artist", "Artists", tags.Artist),
            CreateTagGroup("copyright", "Copyrights", tags.Copyright),
            CreateTagGroup("character", "Characters", tags.Character),
            CreateTagGroup("species", "Species", tags.Species),
            CreateTagGroup("general", "General", tags.General),
            CreateTagGroup("meta", "Meta", tags.Meta),
            CreateTagGroup("lore", "Lore", tags.Lore),
            CreateTagGroup("invalid", "Invalid", tags.Invalid)
        }
        .Where(group => group.Tags.Count > 0)
        .ToList();
    }

    private static PostTagGroup CreateTagGroup(string categoryKey, string categoryLabel, IEnumerable<string> tags)
    {
        return new PostTagGroup
        {
            CategoryKey = categoryKey,
            CategoryLabel = categoryLabel,
            Tags = tags
                .OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
    }
}
