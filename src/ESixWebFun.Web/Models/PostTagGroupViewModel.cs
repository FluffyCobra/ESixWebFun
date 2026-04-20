namespace ESixWebFun.Web.Models;

public sealed class PostTagGroupViewModel
{
    public string CategoryKey { get; init; } = string.Empty;
    public string CategoryLabel { get; init; } = string.Empty;
    public IReadOnlyList<string> Tags { get; init; } = [];
}