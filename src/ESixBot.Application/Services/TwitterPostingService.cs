using ESixBot.Domain.Interfaces;
using XApiDotNet.Domain.Interfaces;

namespace ESixBot.Application.Services;

public class TwitterPostingService : ITwitterPostingService
{
    private readonly IMediaUploadService _mediaUploadService;
    private readonly ITweetService _tweetService;

    public TwitterPostingService(IMediaUploadService mediaUploadService, ITweetService tweetService)
    {
        _mediaUploadService = mediaUploadService;
        _tweetService = tweetService;
    }

    public async Task<string> PostWordCloudAsync(byte[] imageData, string text, CancellationToken cancellationToken = default)
    {
        // Upload the image
        var media = await _mediaUploadService.UploadImageAsync(imageData, "image/png", cancellationToken);

        // Create tweet with image
        var tweet = await _tweetService.CreateTweetAsync(text, [media.MediaId], cancellationToken);

        return tweet.Id;
    }
}
