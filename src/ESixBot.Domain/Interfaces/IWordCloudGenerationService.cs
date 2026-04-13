using ESixBot.Domain.Entities;

namespace ESixBot.Domain.Interfaces;

public interface IWordCloudGenerationService
{
    [Obsolete("Use GenerateForDateAsync(DateOnly, CancellationToken) for date-based clouds or GenerateAsync(CancellationToken) for popular clouds.")]
    Task<WordCloudResult> GenerateAsync(DateOnly targetDate, CancellationToken cancellationToken = default);
    Task<WordCloudResult> GenerateAsync(CancellationToken cancellationToken = default);
    Task<WordCloudResult> GenerateForDateAsync(DateOnly targetDate, CancellationToken cancellationToken = default);
    Task<WordCloudResult> GeneratePopularAsync(CancellationToken cancellationToken = default);
}
