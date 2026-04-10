using ESixSharp.Domain.Entities;

namespace ESixBot.Domain.Entities;

public class ProcessedDayPosts
{
    public DateOnly TargetDate { get; set; }
    public IReadOnlyList<Post> Posts { get; set; } = [];
    public int PostsCount { get; set; }
    public DateTime CachedAtUtc { get; set; }
    public int SchemaVersion { get; set; } = 1;
}