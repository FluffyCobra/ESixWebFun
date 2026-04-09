using ESixBot.Domain.Interfaces;

namespace ESixBot.Bot;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;

    public Worker(ILogger<Worker> logger, IServiceScopeFactory scopeFactory, IConfiguration configuration)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Check for CLI --date argument
        var dateArg = _configuration["date"];
        if (!string.IsNullOrEmpty(dateArg))
        {
            if (DateOnly.TryParse(dateArg, out var targetDate))
            {
                await RunJobAsync(targetDate, stoppingToken);
            }
            else
            {
                _logger.LogError("Invalid date format: {Date}. Use YYYY-MM-DD.", dateArg);
            }
            return; // Exit after manual run
        }

        // Scheduled execution: run daily for previous day
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var targetTime = new TimeSpan(6, 0, 0); // 06:00 UTC default
            var nextRun = now.Date.Add(targetTime);

            if (now.TimeOfDay > targetTime)
                nextRun = nextRun.AddDays(1);

            var delay = nextRun - now;
            _logger.LogInformation("Next run scheduled at: {NextRun} UTC (in {Delay})", nextRun, delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            var yesterday = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1));
            await RunJobAsync(yesterday, stoppingToken);
        }
    }

    private async Task RunJobAsync(DateOnly targetDate, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting bot job for date: {Date}", targetDate);

        using var scope = _scopeFactory.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IBotOrchestrator>();

        var job = await orchestrator.ExecuteAsync(targetDate, cancellationToken);

        if (job.Success)
        {
            _logger.LogInformation(
                "Job completed successfully. Posts: {Posts}, Tags: {Tags}, TweetId: {TweetId}",
                job.PostsProcessed, job.TagsCollected, job.TweetId);
        }
        else
        {
            _logger.LogError("Job failed: {Error}", job.ErrorMessage);
        }
    }
}
