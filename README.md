# ESixWebFun

Website and E621 experimentation surface extracted from the former combined repository. The dedicated Twitter worker now lives in the sibling repository at `../ESixBot`.

## Current Scope

- **ESixWebFun.Domain** — shared entities used by the website experience and word cloud generation
- **ESixWebFun.Application** — word cloud generation and supporting application services used by the website
- **ESixWebFun.Infrastructure** — E621, word cloud, and local persistence wiring for the website stack
- **ESixWebFun.Web** — ASP.NET Core website for experiments and direct E621 interactions

## Website Usage

```bash
dotnet run --project src/ESixWebFun.Web
# Open http://localhost:5000
```

### API Endpoints

- `POST /api/wordcloud/generate` — Generate word cloud for a date (`{ "date": "2026-04-08" }`)
- `GET /api/wordcloud/image/{date}` — Get word cloud PNG image

## Configuration

Keep sensitive values out of `appsettings.json` and use .NET user secrets for local development.

### Local Secret Checklist

- `E621:Username` — required for the website before any e621 API call.
- `E621:ApiKey` — required for the website before any e621 API call.
- `E621:UserAgent` — required configuration for e621 requests, but not a secret; keep it in `appsettings.json` or environment-specific config.

```bash
dotnet user-secrets set "E621:Username" "your_e621_username" --project src/ESixWebFun.Web
dotnet user-secrets set "E621:ApiKey" "your_e621_api_key" --project src/ESixWebFun.Web
```

The website no longer shares its user secrets store with the worker repository.

## Solution Layout

- `ESixWebFun.slnx` is the website-focused solution for this repository.
- It includes the application, infrastructure, and web test projects that belong to the website stack.

## Build & Test

```bash
dotnet build ESixWebFun.slnx
dotnet test tests/ESixWebFun.Web.Tests/ESixWebFun.Web.Tests.csproj
```
