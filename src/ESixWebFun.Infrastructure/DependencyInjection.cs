using ESixWebFun.Application;
using ESixWebFun.Domain.Interfaces;
using ESixWebFun.Infrastructure.Options;
using ESixWebFun.Infrastructure.Persistence;
using ESixSharp.Infrastructure;
using WordCloudNet.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ESixWebFun.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddESixWebFunCore(this IServiceCollection services,
        Action<ESixSharp.Application.Configuration.E621Options>? configureE621 = null,
        Action<WordCloudStorageOptions>? configureWordCloudStorage = null)
    {
        if (configureWordCloudStorage != null)
            services.Configure(configureWordCloudStorage);

        services.AddESixSharp(configureE621);
        services.AddWordCloudNet();
        services.AddESixWebFunCoreApplication();
        services.AddSingleton<IProcessedDayPostRepository, SqliteProcessedDayPostRepository>();

        return services;
    }

    public static IServiceCollection AddESixWebFunWebHost(this IServiceCollection services,
        Action<ESixSharp.Application.Configuration.E621Options>? configureE621 = null,
        Action<WordCloudStorageOptions>? configureWordCloudStorage = null)
    {
        services.AddESixWebFunCore(configureE621, configureWordCloudStorage);
        return services;
    }
}
