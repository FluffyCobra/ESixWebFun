using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixSharp.Domain.Enums;

namespace ESixBot.Application.Services;

public class BotOrchestrator : IBotOrchestrator
{
    private readonly IWordCloudGenerationService _wordCloudService;
    private readonly ITwitterPostingService _twitterService;

    public BotOrchestrator(
        IWordCloudGenerationService wordCloudService,
        ITwitterPostingService twitterService)
    {
        _wordCloudService = wordCloudService;
        _twitterService = twitterService;
    }

    public async Task<BotJob> ExecuteAsync(DateOnly targetDate, CancellationToken cancellationToken = default)
    {
        var job = new BotJob
        {
            TargetDate = targetDate,
            StartedAt = DateTime.UtcNow
        };

        try
        {
            // Step 1-3: Fetch posts, extract tags, generate word cloud
            var result = await _wordCloudService.GenerateForDateAsync(targetDate, ApiSiteVariant.Safe, cancellationToken);
            job.TagsCollected = result.TotalTags;
            job.PostsProcessed = result.PostsAnalyzed;

            // Step 4-5: Upload image and create tweet
            var tweetText = $"E621 Tag Cloud for {targetDate:yyyy-MM-dd} — {result.PostsAnalyzed} posts, {result.TotalTags} unique tags #e621 #wordcloud";
            var tweetId = await _twitterService.PostWordCloudAsync(result.ImageData, tweetText, cancellationToken);

            job.TweetId = tweetId;
            job.Success = true;
        }
        catch (Exception ex)
        {
            job.Success = false;
            job.ErrorMessage = ex.Message;
        }
        finally
        {
            job.CompletedAt = DateTime.UtcNow;
        }

        return job;
    }
}
