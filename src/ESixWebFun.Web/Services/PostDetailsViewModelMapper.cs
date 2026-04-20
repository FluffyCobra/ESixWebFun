using ESixWebFun.Web.Models;
using ESixSharp.Domain.Entities;

namespace ESixWebFun.Web.Services;

public sealed class PostDetailsViewModelMapper
{
    public PostDetailsViewModel ToViewModel(IReadOnlyList<PostComment> comments)
    {
        return new PostDetailsViewModel
        {
            Comments = comments.Select(comment => new PostCommentViewModel
            {
                Id = comment.Id,
                Body = comment.Body,
                CreatorName = comment.CreatorName,
                CreatedAt = comment.CreatedAt,
                Score = comment.Score
            }).ToArray()
        };
    }
}