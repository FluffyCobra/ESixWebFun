using ESixSharp.Domain.Entities;
using ESixSharp.Domain.Enums;
using ESixWebFun.Domain.Entities;

namespace ESixWebFun.Domain.Interfaces;

public interface ITagNerdleService
{
    Task<TagNerdleRound> GetNewRoundAsync(Tag? continuingTag, ApiSiteVariant variant, CancellationToken cancellationToken = default);
}
