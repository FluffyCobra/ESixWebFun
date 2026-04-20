namespace ESixWebFun.Web.Models;

public sealed class PostCommentViewModel
{
    public int Id { get; init; }
    public string Body { get; init; } = string.Empty;
    public string CreatorName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public int Score { get; init; }
}