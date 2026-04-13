namespace ESixBot.Domain.Entities;

public class PostSummary
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string OriginalImageUrl { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public List<PostTagGroup> TagGroups { get; set; } = [];
}
