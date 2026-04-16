namespace ESixBot.Web.Models;

public sealed class PostViewModel
{
    public int Id { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string OriginalImageUrl { get; init; } = string.Empty;
    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyList<PostTagGroupViewModel> TagGroups { get; init; } = [];
}