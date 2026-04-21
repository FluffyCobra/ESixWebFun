using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using ESixSharp.Domain.Interfaces;
using ESixWebFun.Domain.Entities;
using ESixWebFun.Domain.Interfaces;

namespace ESixWebFun.Application.Services;

public class TagNerdleService : ITagNerdleService
{
    private readonly ITagSearchService _tagSearchService;
    private readonly IPostSearchService _postSearchService;

    public TagNerdleService(ITagSearchService tagSearchService, IPostSearchService postSearchService)
    {
        _tagSearchService = tagSearchService;
        _postSearchService = postSearchService;
    }

    public async Task<TagNerdleRound> GetNewRoundAsync(Tag? continuingTag, ApiSiteVariant variant, CancellationToken cancellationToken = default)
    {
        var tag1 = continuingTag ?? await GetRandomTagAsync(null, cancellationToken);
        var tag2 = await GetRandomTagAsync(tag1.Name, cancellationToken);

        var post1Task = GetSamplePostAsync(tag1.Name, variant, cancellationToken);
        var post2Task = GetSamplePostAsync(tag2.Name, variant, cancellationToken);
        await Task.WhenAll(post1Task, post2Task);

        return new TagNerdleRound
        {
            Tag1 = tag1,
            Tag2 = tag2,
            SamplePost1 = await post1Task,
            SamplePost2 = await post2Task
        };
    }

    private async Task<Tag> GetRandomTagAsync(string? excludeName, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var page = Random.Shared.Next(1, 16);
            var tags = await _tagSearchService.SearchTagsAsync("*", "count", null, 75, page, cancellationToken);

            var candidates = tags
                .Where(t => t.PostCount >= 500 && t.Name != excludeName)
                .ToList();

            if (candidates.Count > 0)
                return candidates[Random.Shared.Next(candidates.Count)];
        }

        throw new InvalidOperationException("Could not find a suitable random tag after multiple attempts.");
    }

    private async Task<Post?> GetSamplePostAsync(string tagName, ApiSiteVariant variant, CancellationToken cancellationToken)
    {
        try
        {
            var posts = await _postSearchService.SearchPostsAsync(
                $"{tagName} order:random",
                limit: 1,
                page: 1,
                apiSiteVariant: variant,
                cancellationToken: cancellationToken);

            return posts.Count > 0 ? posts[0] : null;
        }
        catch
        {
            return null;
        }
    }
}
