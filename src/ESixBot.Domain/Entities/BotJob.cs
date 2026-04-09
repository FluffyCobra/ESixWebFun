namespace ESixBot.Domain.Entities;

public class BotJob
{
    public DateOnly TargetDate { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int TagsCollected { get; set; }
    public int PostsProcessed { get; set; }
    public string? TweetId { get; set; }
}
