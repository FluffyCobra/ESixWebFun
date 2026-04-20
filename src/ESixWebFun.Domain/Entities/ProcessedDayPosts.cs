using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Domain.Entities;

public class ProcessedDayPosts
{
    public DateOnly TargetDate { get; set; }
    public ApiSiteVariant ApiSiteVariant { get; set; } = ApiSiteVariant.Safe;
    public IReadOnlyList<Post> Posts { get; set; } = [];
    public int PostsCount { get; set; }
    public DateTime CachedAtUtc { get; set; }
    public int SchemaVersion { get; set; } = 1;
}