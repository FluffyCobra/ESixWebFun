using System.Collections.Concurrent;
using ESixWebFun.Domain.Entities;
using ESixWebFun.Domain.Interfaces;
using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using ESixSharp.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using WordCloudNet.Domain.Interfaces;
using WordCloudNet.Domain.Models;

namespace ESixWebFun.Application.Services;

public class WordCloudGenerationService : IWordCloudGenerationService
{
    private static readonly ConcurrentDictionary<(DateOnly TargetDate, ApiSiteVariant ApiSiteVariant), SemaphoreSlim> ProcessedDayLocks = new();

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

    public Task<WordCloudResult> GenerateAsync(CancellationToken cancellationToken = default)
    {
        return GeneratePopularAsync(ApiSiteVariant.Safe, cancellationToken);
    }

    public async Task<WordCloudResult> GenerateForDateAsync(DateOnly targetDate, ApiSiteVariant apiSiteVariant = ApiSiteVariant.Safe, CancellationToken cancellationToken = default)
    {
        var posts = await GetPostsForDateAsync(targetDate, apiSiteVariant, cancellationToken);
        return await BuildWordCloudResultAsync(posts, targetDate, cancellationToken);
    }

    public async Task<WordCloudResult> GeneratePopularAsync(ApiSiteVariant apiSiteVariant = ApiSiteVariant.Safe, CancellationToken cancellationToken = default)
    {
        var posts = await _postSearchService.GetPopularPostsAsync(date: null, scale: "day", apiSiteVariant, cancellationToken);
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
            FileExtension = p.FileExtension,
            MediaKind = p.MediaKind,
            Rating = p.Rating,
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

    private async Task<IReadOnlyList<Post>> GetPostsForDateAsync(DateOnly targetDate, ApiSiteVariant apiSiteVariant, CancellationToken cancellationToken)
    {
        var cachedSnapshot = await _processedDayPostRepository.GetByDateAsync(targetDate, apiSiteVariant, cancellationToken);
        if (cachedSnapshot is not null)
        {
            _logger.LogInformation("Word cloud cache hit for {TargetDate} and {ApiSiteVariant} with {PostsCount} posts.", targetDate, apiSiteVariant, cachedSnapshot.PostsCount);
            return cachedSnapshot.Posts;
        }

        _logger.LogInformation("Word cloud cache miss for {TargetDate} and {ApiSiteVariant}. Fetching posts from source API.", targetDate, apiSiteVariant);

        var cacheKey = (targetDate, apiSiteVariant);
        var dayLock = ProcessedDayLocks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await dayLock.WaitAsync(cancellationToken);

        try
        {
            cachedSnapshot = await _processedDayPostRepository.GetByDateAsync(targetDate, apiSiteVariant, cancellationToken);
            if (cachedSnapshot is not null)
            {
                _logger.LogInformation("Word cloud cache hit for {TargetDate} and {ApiSiteVariant} after waiting on in-flight generation.", targetDate, apiSiteVariant);
                return cachedSnapshot.Posts;
            }

            var dateTag = $"date:{targetDate:yyyy-MM-dd}";
            var posts = await _postSearchService.SearchAllPostsAsync(dateTag, maxPages: 10, apiSiteVariant, cancellationToken);
            var postSnapshot = posts.ToList().AsReadOnly();

            await _processedDayPostRepository.SaveAsync(new ProcessedDayPosts
            {
                TargetDate = targetDate,
                ApiSiteVariant = apiSiteVariant,
                Posts = postSnapshot,
                PostsCount = postSnapshot.Count,
                CachedAtUtc = DateTime.UtcNow
            }, cancellationToken);

            _logger.LogInformation("Word cloud cache populated for {TargetDate} and {ApiSiteVariant} with {PostsCount} posts.", targetDate, apiSiteVariant, postSnapshot.Count);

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
