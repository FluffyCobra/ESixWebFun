using ESixBot.Domain.Entities;

namespace ESixBot.Domain.Interfaces;

public interface IProcessedDayPostRepository
{
    Task<ProcessedDayPosts?> GetByDateAsync(DateOnly targetDate, CancellationToken cancellationToken = default);
    Task SaveAsync(ProcessedDayPosts snapshot, CancellationToken cancellationToken = default);
}