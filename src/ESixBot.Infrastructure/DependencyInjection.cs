using ESixBot.Application;
using ESixSharp.Infrastructure;
using XApiDotNet.Infrastructure;
using WordCloudNet.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ESixBot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddESixBot(this IServiceCollection services,
        Action<ESixSharp.Application.Configuration.E621Options>? configureE621 = null,
        Action<XApiDotNet.Application.Configuration.TwitterOptions>? configureTwitter = null)
    {
        services.AddESixSharp(configureE621);
        services.AddXApiDotNet(configureTwitter);
        services.AddWordCloudNet();
        services.AddESixBotApplication();

        return services;
    }
}
