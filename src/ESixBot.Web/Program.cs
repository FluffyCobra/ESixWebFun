using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixBot.Infrastructure;
using ESixBot.Infrastructure.Options;
using ESixBot.Web.Components;
using ESixBot.Web.Services;
using ESixSharp.Application.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<WordCloudUiState>();
builder.Services.AddSingleton<WordCloudViewModelMapper>();
builder.Services.AddSingleton<PostDetailsViewModelMapper>();

builder.Services.AddESixBot(
    configureE621: options => builder.Configuration.GetSection(E621Options.SectionName).Bind(options),
    configureWordCloudStorage: options => builder.Configuration.GetSection(WordCloudStorageOptions.SectionName).Bind(options)
);

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
