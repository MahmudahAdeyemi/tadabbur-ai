# Tadabbur AI

A daily Quran companion: read a short portion each day, understand it through
explanations grounded in real tafsir (with sources shown), and reflect privately.

Built for the BuildGood Ramadan Global Buildathon 2026.

## Structure

| Folder | What it is |
|---|---|
| `Domain/` | Core rules (e.g. a verse reference that can't be invalid). Depends on nothing. |
| `Application/` | Use cases and interfaces. Depends only on Domain. |
| `Infrastructure/` | Database (PostgreSQL + EF Core), accounts (ASP.NET Core Identity), Quran Foundation API. |
| `api/` | ASP.NET Core Web API (.NET 9). |
| `web/` | React + TypeScript frontend (Vite). |

## Run locally

**API** (needs the .NET 9 SDK)
```
dotnet user-secrets set "ConnectionStrings:Database" "<PostgreSQL connection string>" --project api
dotnet user-secrets set "QuranFoundation:ClientId" "<client id>" --project api
dotnet user-secrets set "QuranFoundation:ClientSecret" "<client secret>" --project api
dotnet run --project api
```
The database tables and the demo account are created automatically on startup.

**Web** (needs Node.js 20+)
```
cd web
npm install
npm run dev
```
Open http://localhost:5173 and click **Try the demo**.

## Content sources
Quran text, translations and tafsir come from the Quran Foundation Content API.
