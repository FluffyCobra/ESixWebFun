using ESixBot.Bot;
using ESixBot.Infrastructure;
using ESixBot.Infrastructure.Options;
using ESixSharp.Application.Configuration;
using XApiDotNet.Application.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddESixBot(
    configureE621: options => builder.Configuration.GetSection(E621Options.SectionName).Bind(options),
    configureTwitter: options => builder.Configuration.GetSection(TwitterOptions.SectionName).Bind(options),
    configureWordCloudStorage: options => builder.Configuration.GetSection(WordCloudStorageOptions.SectionName).Bind(options)
);

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
