using ESixSharp.Domain.Enums;

namespace ESixWebFun.Web.Models;

public sealed class PostViewModel
{
    public int Id { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string OriginalImageUrl { get; init; } = string.Empty;
    public string FileExtension { get; init; } = string.Empty;
    public MediaKind MediaKind { get; init; }
    public Rating Rating { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyList<PostTagGroupViewModel> TagGroups { get; init; } = [];
}