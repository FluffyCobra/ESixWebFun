using ESixWebFun.Application.Services;
using ESixWebFun.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ESixWebFun.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddESixWebFunCoreApplication(this IServiceCollection services)
    {
        services.AddScoped<IWordCloudGenerationService, WordCloudGenerationService>();
        services.AddScoped<ITagNerdleService, TagNerdleService>();
        services.AddScoped<ITagWordleService, TagWordleService>();
        return services;
    }
}
