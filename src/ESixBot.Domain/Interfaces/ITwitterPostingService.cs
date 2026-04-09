namespace ESixBot.Domain.Interfaces;

public interface ITwitterPostingService
{
    Task<string> PostWordCloudAsync(byte[] imageData, string text, CancellationToken cancellationToken = default);
}
