namespace ESixWebFun.Domain.Entities;

public class WordCloudResult
{
    public byte[] ImageData { get; set; } = [];
    public string SvgContent { get; set; } = string.Empty;
    public int TotalTags { get; set; }
    public int PostsAnalyzed { get; set; }
    public DateOnly TargetDate { get; set; }
    public IReadOnlyList<PostSummary> Posts { get; set; } = [];
}
