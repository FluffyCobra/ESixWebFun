using ESixWebFun.Domain.Entities;
using ESixWebFun.Web.Models;

namespace ESixWebFun.Web.Services;

public sealed class WordCloudViewModelMapper
{
    public WordCloudPageResult ToPageResult(WordCloudResult result, WordCloudMode mode)
    {
        return new WordCloudPageResult
        {
            SvgContent = result.SvgContent,
            TotalTags = result.TotalTags,
            PostsAnalyzed = result.PostsAnalyzed,
            TargetDate = result.TargetDate.ToString("yyyy-MM-dd"),
            Mode = mode,
            Posts = result.Posts.Select(ToPostViewModel).ToArray()
        };
    }

    public PostViewModel ToViewModel(PostSummary post)
    {
        return ToPostViewModel(post);
    }

    private static PostViewModel ToPostViewModel(PostSummary post)
    {
        return new PostViewModel
        {
            Id = post.Id,
            ImageUrl = post.ImageUrl,
            OriginalImageUrl = post.OriginalImageUrl,
            FileExtension = post.FileExtension,
            MediaKind = post.MediaKind,
            Rating = post.Rating,
            Tags = post.Tags.ToArray(),
            TagGroups = post.TagGroups.Select(ToTagGroupViewModel).ToArray()
        };
    }

    private static PostTagGroupViewModel ToTagGroupViewModel(PostTagGroup tagGroup)
    {
        return new PostTagGroupViewModel
        {
            CategoryKey = tagGroup.CategoryKey,
            CategoryLabel = tagGroup.CategoryLabel,
            Tags = tagGroup.Tags.ToArray()
        };
    }
}