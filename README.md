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

Edit `appsettings.json` with your E621 and Twitter credentials.

## Build & Test

```bash
dotnet build
dotnet test
```
