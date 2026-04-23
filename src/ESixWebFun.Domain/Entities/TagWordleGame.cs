using ESixSharp.Domain.Enums;

namespace ESixWebFun.Domain.Entities;

public enum TagWordlePhase
{
    Idle,
    Playing,
    Won,
    Lost
}

public sealed class TagWordleGame
{
    public string AnswerTag { get; init; } = string.Empty;
    public List<TagWordleAttempt> Attempts { get; init; } = [];
    public List<PostSummary> RevealedPosts { get; init; } = [];
    public int MaxAttempts { get; init; }
    public TagWordlePhase Phase { get; set; }
    public ApiSiteVariant ApiSiteVariant { get; init; }
}
