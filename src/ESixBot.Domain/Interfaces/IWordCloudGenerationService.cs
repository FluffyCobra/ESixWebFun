using ESixBot.Domain.Entities;

namespace ESixBot.Domain.Interfaces;

public interface IWordCloudGenerationService
{
    Task<WordCloudResult> GenerateAsync(DateOnly targetDate, CancellationToken cancellationToken = default);
}
