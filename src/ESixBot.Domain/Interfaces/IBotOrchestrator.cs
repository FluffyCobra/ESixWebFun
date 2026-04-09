using ESixBot.Domain.Entities;

namespace ESixBot.Domain.Interfaces;

public interface IBotOrchestrator
{
    Task<BotJob> ExecuteAsync(DateOnly targetDate, CancellationToken cancellationToken = default);
}
