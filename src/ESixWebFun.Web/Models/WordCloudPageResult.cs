namespace ESixWebFun.Web.Models;

public sealed class WordCloudPageResult
{
    public string SvgContent { get; init; } = string.Empty;
    public int TotalTags { get; init; }
    public int PostsAnalyzed { get; init; }
    public string TargetDate { get; init; } = string.Empty;
    public WordCloudMode Mode { get; init; }
    public IReadOnlyList<PostViewModel> Posts { get; init; } = [];
}