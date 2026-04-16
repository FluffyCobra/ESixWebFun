using ESixBot.Domain.Entities;
using ESixSharp.Domain.Enums;

namespace ESixBot.Domain.Interfaces;

public interface IProcessedDayPostRepository
{
    Task<ProcessedDayPosts?> GetByDateAsync(DateOnly targetDate, ApiSiteVariant apiSiteVariant, CancellationToken cancellationToken = default);
    Task SaveAsync(ProcessedDayPosts snapshot, CancellationToken cancellationToken = default);
}