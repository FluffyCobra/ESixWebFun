using ESixBot.Application;
using ESixBot.Domain.Interfaces;
using ESixBot.Infrastructure.Options;
using ESixBot.Infrastructure.Persistence;
using ESixSharp.Infrastructure;
using XApiDotNet.Infrastructure;
using WordCloudNet.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ESixBot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddESixBot(this IServiceCollection services,
        Action<ESixSharp.Application.Configuration.E621Options>? configureE621 = null,
        Action<XApiDotNet.Application.Configuration.TwitterOptions>? configureTwitter = null,
        Action<WordCloudStorageOptions>? configureWordCloudStorage = null)
    {
        if (configureWordCloudStorage != null)
            services.Configure(configureWordCloudStorage);

        services.AddESixSharp(configureE621);
        services.AddXApiDotNet(configureTwitter);
        services.AddWordCloudNet();
        services.AddESixBotApplication();
        services.AddSingleton<IProcessedDayPostRepository, SqliteProcessedDayPostRepository>();

        return services;
    }
}
