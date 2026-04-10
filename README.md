# ESixBot

Bot + Website that orchestrates E621 tag collection, word cloud generation, and Twitter posting.

## Structure

- **ESixBot.Domain** — `BotJob`, `WordCloudResult`, orchestrator interfaces
- **ESixBot.Application** — `BotOrchestrator`, `WordCloudGenerationService`, `TwitterPostingService`
- **ESixBot.Infrastructure** — DI wiring for all dependencies
- **ESixBot.Bot** — Worker Service with daily scheduling and CLI support
- **ESixBot.Web** — ASP.NET Core website with word cloud generation UI and API

## Bot Usage

```bash
# Scheduled mode (runs daily at 06:00 UTC)
dotnet run --project src/ESixBot.Bot

# Manual mode for a specific date
dotnet run --project src/ESixBot.Bot -- --date 2026-04-08
```

## Website

```bash
dotnet run --project src/ESixBot.Web
# Open http://localhost:5000
```

### API Endpoints

- `POST /api/wordcloud/generate` — Generate word cloud for a date (`{ "date": "2026-04-08" }`)
- `GET /api/wordcloud/image/{date}` — Get word cloud PNG image

## Configuration

Keep sensitive values out of `appsettings.json` and use .NET user secrets for local development.

### Local Secret Checklist

- `E621:Username` — required for `ESixBot.Web` and `ESixBot.Bot` before any e621 API call.
- `E621:ApiKey` — required for `ESixBot.Web` and `ESixBot.Bot` before any e621 API call.
- `Twitter:BearerToken` — required for `ESixBot.Bot` before any Twitter/X API call.
- `E621:UserAgent` — required configuration for e621 requests, but not a secret; keep it in `appsettings.json` or environment-specific config.

```bash
dotnet user-secrets set "E621:Username" "your_e621_username" --project src/ESixBot.Web
dotnet user-secrets set "E621:ApiKey" "your_e621_api_key" --project src/ESixBot.Web
dotnet user-secrets set "Twitter:BearerToken" "your_twitter_bearer_token" --project src/ESixBot.Bot
```

`ESixBot.Web` and `ESixBot.Bot` share the same `UserSecretsId`, so local secrets live in one store. E621 credentials are available to both hosts, and the bot reads `Twitter:BearerToken` from that same shared user secrets store during development.

If `E621:Username`, `E621:ApiKey`, or `Twitter:BearerToken` are missing, the relevant client now fails fast with a configuration error before issuing any outbound request.

## Build & Test

```bash
dotnet build
dotnet test
```
