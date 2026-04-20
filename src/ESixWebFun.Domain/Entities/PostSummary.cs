using ESixSharp.Domain.Enums;

namespace ESixWebFun.Domain.Entities;

public class PostSummary
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string OriginalImageUrl { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public MediaKind MediaKind { get; set; }
    public Rating Rating { get; set; }
    public List<string> Tags { get; set; } = [];
    public List<PostTagGroup> TagGroups { get; set; } = [];
}
