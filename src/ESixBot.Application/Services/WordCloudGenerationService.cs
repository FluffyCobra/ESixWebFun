using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixSharp.Domain.Interfaces;
using WordCloudNet.Domain.Interfaces;
using WordCloudNet.Domain.Models;

namespace ESixBot.Application.Services;

public class WordCloudGenerationService : IWordCloudGenerationService
{
    private readonly IPostSearchService _postSearchService;
    private readonly ITagAggregator _tagAggregator;
    private readonly IWordCloudGenerator _wordCloudGenerator;

    public WordCloudGenerationService(
        IPostSearchService postSearchService,
        ITagAggregator tagAggregator,
        IWordCloudGenerator wordCloudGenerator)
    {
        _postSearchService = postSearchService;
        _tagAggregator = tagAggregator;
        _wordCloudGenerator = wordCloudGenerator;
    }

    public async Task<WordCloudResult> GenerateAsync(DateOnly targetDate, CancellationToken cancellationToken = default)
    {
        // Search for posts from the target date
        var dateTag = $"date:{targetDate:yyyy-MM-dd}";
        var posts = await _postSearchService.SearchAllPostsAsync(dateTag, maxPages: 10, cancellationToken);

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
            Width = 1200,
            Height = 675, // 16:9 aspect ratio
            MaxWords = 150,
            OutputFormat = WordCloudNet.Domain.Enums.OutputFormat.Both
        };

        // Generate both PNG and HTML
        var imageData = await _wordCloudGenerator.GenerateImageAsync(items, options);
        var svgContent = await _wordCloudGenerator.GenerateSvgAsync(items, options);

        var postSummaries = posts.Select(p => new PostSummary
        {
            Id = p.Id,
            Tags = p.Tags.GetAllTags().ToList()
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
}
