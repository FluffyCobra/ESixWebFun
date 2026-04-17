namespace ESixBot.Web.Models;

public sealed class PostDetailsViewModel
{
    public IReadOnlyList<PostCommentViewModel> Comments { get; init; } = [];
}