namespace ESixWebFun.Web.Models;

public sealed class PostDetailsViewModel
{
    public IReadOnlyList<PostCommentViewModel> Comments { get; init; } = [];
}