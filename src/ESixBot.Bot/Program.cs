using ESixBot.Bot;
using ESixBot.Infrastructure;
using ESixSharp.Application.Configuration;
using XApiDotNet.Application.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddESixBot(
    configureE621: options => builder.Configuration.GetSection(E621Options.SectionName).Bind(options),
    configureTwitter: options => builder.Configuration.GetSection(TwitterOptions.SectionName).Bind(options)
);

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
