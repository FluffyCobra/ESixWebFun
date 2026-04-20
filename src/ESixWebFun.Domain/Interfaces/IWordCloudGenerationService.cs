using ESixWebFun.Domain.Entities;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Domain.Interfaces;

public interface IWordCloudGenerationService
{
    Task<WordCloudResult> GenerateAsync(CancellationToken cancellationToken = default);
    Task<WordCloudResult> GenerateForDateAsync(DateOnly targetDate, ApiSiteVariant apiSiteVariant = ApiSiteVariant.Safe, CancellationToken cancellationToken = default);
    Task<WordCloudResult> GeneratePopularAsync(ApiSiteVariant apiSiteVariant = ApiSiteVariant.Safe, CancellationToken cancellationToken = default);
}
