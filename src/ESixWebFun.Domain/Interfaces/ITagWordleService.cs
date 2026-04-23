using ESixSharp.Domain.Enums;
using ESixWebFun.Domain.Entities;

namespace ESixWebFun.Domain.Interfaces;

public interface ITagWordleService
{
    Task<TagWordleGame> StartGameAsync(ApiSiteVariant apiSiteVariant, CancellationToken cancellationToken = default);
    Task<TagWordleGame> SubmitGuessAsync(TagWordleGame game, string guess, CancellationToken cancellationToken = default);
}
