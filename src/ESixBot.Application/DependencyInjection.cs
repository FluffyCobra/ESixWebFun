using ESixBot.Application.Services;
using ESixBot.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ESixBot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddESixBotApplication(this IServiceCollection services)
    {
        services.AddScoped<IWordCloudGenerationService, WordCloudGenerationService>();
        services.AddScoped<ITwitterPostingService, TwitterPostingService>();
        services.AddScoped<IBotOrchestrator, BotOrchestrator>();
        return services;
    }
}
