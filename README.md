# TripWise

[![CI](https://github.com/miya-tseng/tripwise/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/miya-tseng/tripwise/actions/workflows/ci.yml)

A trip planner built to practice **unit, integration and E2E testing** in .NET.

Plan a trip day by day: add activities with time slots, prevent overlapping schedules, and keep track of your budget.

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 10 Web API (Controllers), lightweight DDD |
| Database | PostgreSQL 17, EF Core 10 (Npgsql) |
| Frontend | Vue 3, TypeScript, Vite, Vue Router, Pinia |
| Unit tests | NUnit |
| Integration tests | NUnit + Testcontainers (real PostgreSQL) |
| E2E tests | NUnit + Playwright for .NET |
| Frontend tests | Vitest + Vue Test Utils |

## Project Structure

```
tripwise/
├── TripWise.slnx                  # .NET solution
├── global.json                    # pins .NET SDK 10.x
├── docker-compose.yml             # local PostgreSQL
├── backend/
│   ├── TripWise.Domain/           # entities, value objects, repository interfaces (no dependencies)
│   ├── TripWise.Application/      # services and DTOs
│   ├── TripWise.Infrastructure/   # EF Core DbContext, configurations, migrations, repositories
│   ├── TripWise.Api/              # controllers, middleware, Program.cs
│   ├── TripWise.UnitTests/
│   ├── TripWise.IntegrationTests/
│   └── TripWise.E2ETests/
└── frontend/                      # Vue 3 + TypeScript
```

### Layer dependencies

Each layer is its own project, so the compiler enforces the dependency direction:

```
Api ──► Application ──► Domain
 │                        ▲
 └──► Infrastructure ─────┘ (also references Application)
```

`TripWise.Domain` has no package or project references. Infrastructure services are registered with `AddInfrastructure()` and application services with `AddApplication()`.

## Getting Started

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/) 24+
- Docker (Docker Desktop, OrbStack or Rancher Desktop)

### Run locally

```bash
# 1. Start PostgreSQL
docker compose up -d

# 2. Restore tools and apply database migrations
dotnet tool restore
dotnet ef database update --project backend/TripWise.Infrastructure --startup-project backend/TripWise.Api

# 3. Start the API (http://localhost:5022)
dotnet run --project backend/TripWise.Api

# 4. Start the frontend in another terminal (http://localhost:5173)
cd frontend
npm install
npm run dev
```

Check the API is connected to the database: http://localhost:5022/health should return `Healthy`.

### Accounts and sharing

Everyone signs in before using TripWise: with an email and password, or with Google when it is set up. Each trip has an owner, who can share it with an invite link that adds people as **editors** (can change the plan) or **viewers** (can only look), see the members, change their roles, remove them and turn the link off. AI chats are personal.

To turn on Google sign-in, create an OAuth client in the Google Cloud console (APIs & Services → Credentials → Create credentials → OAuth client ID → Web application) with the authorized redirect URI `http://localhost:5173/api/auth/google/callback`, then:

```bash
dotnet user-secrets set "Authentication:Google:ClientId" "<client id>" --project backend/TripWise.Api
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>" --project backend/TripWise.Api
```

"Forgot password?" on the sign-in page emails a link to choose a new password; the link works once, for 1 day. Without mail settings the email is written to the API log, so you can open the link from there while developing. To send real email, configure SMTP:

```bash
dotnet user-secrets set "Mail:From" "TripWise <no-reply@example.com>" --project backend/TripWise.Api
dotnet user-secrets set "Mail:Smtp:Host" "<smtp host>" --project backend/TripWise.Api
dotnet user-secrets set "Mail:Smtp:UserName" "<user>" --project backend/TripWise.Api
dotnet user-secrets set "Mail:Smtp:Password" "<password>" --project backend/TripWise.Api
```

`Mail:Smtp:Port` defaults to 587 and `Mail:Smtp:EnableSsl` to `true`.

### Exchange rates

Costs are converted to TWD with the latest rates from [open.er-api.com](https://www.exchangerate-api.com) (no API key, cached for 6 hours). To work offline or run E2E tests without calling the real API, start the API with fixed rates:

```bash
ExchangeRates__Provider=Fake dotnet run --project backend/TripWise.Api
```

### Google Places

Place search uses Google Places API (New) when an API key is configured, and fake Tokyo / Kyoto / Taipei places otherwise. The key is only used by the API and is never sent to the browser.

```bash
dotnet user-secrets set "GooglePlaces:ApiKey" "<server key>" --project backend/TripWise.Api
```

Optional settings: `GooglePlaces:LanguageCode` (default `zh-TW`) and `GooglePlaces:Provider=Fake` to force fake places.

E2E tests expect fake places, fake AI and fixed rates; `scripts/e2e.sh` sets these up for you (see [Running Tests](#running-tests)).

### AI suggestions (Gemini)

"Suggestions" asks Gemini for places that are usually planned together with an activity's place, then resolves each one to a real place with Google Places. Without a key, fake suggestions are used.

```bash
dotnet user-secrets set "Gemini:ApiKey" "<gemini key>" --project backend/TripWise.Api
```

Defaults: `Gemini:Model=gemini-3.5-flash-lite` with fallback `gemini-3.1-flash-lite`, results cached per place for 24 hours. Use a key from a project **without billing** to stay on the free tier.

### Plan with AI (Gemini agent)

Every page has a ✨ button in the bottom-right corner that opens a chat with a Gemini agent. The interface is in English; the agent answers in the language of the question (Chinese questions get Traditional Chinese answers).

- It knows which page is open and gets that page's data, so it can answer questions such as "what does this chart mean?" on the overview or "what is left to book?" on the checklist.
- On the home and all trips pages, describe where and when to go (e.g. "4 days in Kyoto in December, love temples and food"). It proposes a new trip with its activities, and the trip is created only after pressing **Create trip**.
- On a trip's pages, ask for changes (e.g. "make day 2 relaxed"). Changes are applied only after pressing **Apply**. The chat follows the trip across its pages.
- Chats are saved in the database: one per trip and one for planning a new trip. They are kept across devices and deleted with their trip; only the latest 60 messages are kept.
- Trips and activities are named in the language of the question. When the question has no clear language (only dates or numbers), the language of the app is used.

It uses function calling to create a trip and to add, move and remove activities. Places are resolved with Google Places, and every proposal goes through the same domain rules as manual edits. It uses the same `Gemini:ApiKey`. Without a key, a fake planner is used. It understands "Kyoto for 2 days from 2026-12-10", "把淺草寺加到第 1 天", "Remove Breakfast", "Plan my trip", and questions about the current page.

Optional settings: `Gemini:PlannerModel` and `Gemini:PlannerFallbackModels` (default to `Gemini:Model` and `Gemini:FallbackModels`). A model with stronger tool use, such as a non-lite Flash model, gives better itineraries.

Usage limits keep the free tier from running out:

| Setting | Default | What it limits |
|---|---|---|
| `Planner:RequestsPerMinute` | 10 (60 in Development) | Chat messages per client IP per minute; more get `429` |
| `Planner:DailyModelCalls` | 300 | Gemini calls per day for all users; one message can use up to 8. When it runs out the planner answers `429` until the next day |
| `Gemini:PlannerMaxOutputTokens` | 4096 | Tokens Gemini may generate per call |

### Travel between places

Between two consecutive places on a day, the itinerary shows how to get there (transit by default, or walk / drive per leg), the travel time and distance, and warns when there is not enough time between the activities. When the night before has a stay, the day starts at that hotel, and it ends with the way back to tonight's hotel. Times come from the Google **Routes API** with the same `GooglePlaces:ApiKey`, so that key must also allow `routes.googleapis.com`. Each leg is cached for 24 hours (`GoogleRoutes:CacheDuration`). Without a key, or with `GooglePlaces:Provider=Fake`, times are estimated from the straight-line distance. When no public transport route is found (Google does not offer transit routes in Japan), walking is shown for up to 2 km and driving for longer distances.

### Best route for a day

Each day with at least two places that can move has a **Best route** button. It reorders those places to shorten the travel (all orders are tried for up to 8 places, nearest neighbour plus 2-opt above that, starting from last night's stay and ending at tonight's stay when there are stays), then re-times them back to back with the travel time in between, keeping each activity's length. Booked or paid activities and activities without a place never move. The new order is only a preview until **Apply new order**; after applying, **Undo** puts the previous times back.

### Day map

Each day can show its places on a map (Maps JavaScript API). The map needs a **separate browser key** restricted by HTTP referrer, set in `frontend/.env.local` (git-ignored):

```bash
VITE_GOOGLE_MAPS_BROWSER_KEY=<browser key>
VITE_GOOGLE_MAPS_MAP_ID=<map id, optional, defaults to DEMO_MAP_ID>
```

Without a browser key the map button is hidden and the Google Maps links still work. The map script only loads when a day's map is opened.

### Add a migration

```bash
dotnet ef migrations add <Name> \
  --project backend/TripWise.Infrastructure \
  --startup-project backend/TripWise.Api \
  --output-dir Data/Migrations
```

## Running Tests

```bash
# Backend (from the repo root)
dotnet test

# Frontend
cd frontend
npm run test:unit
```

E2E tests run against their own API (port 5023), frontend (port 5174) and database (`tripwise_e2e`, rebuilt on every run), so they never touch your data and can run while your dev servers are up:

```bash
./scripts/e2e.sh
./scripts/e2e.sh --filter "FullyQualifiedName~AuthTests"
```

Logs are written to `.e2e/`. Docker must be running.

## Features

- [x] Trips: create, edit, delete, destination, all trips by month
- [x] Activities with time slots, overlap prevention, drag to move, categories, booking status, notes and links
- [x] Timeline, board and table views with filters
- [x] Stays per night, "same as last night", quick check-outs
- [x] Budget in each currency, converted to TWD; overview of spend and what still needs attention
- [x] Checklist of things to book and to pack
- [x] Real places with Google Places, Google Maps links, day map
- [x] Travel time and distance between places, best route for a day
- [x] Nearby ideas and alternatives when a place falls through
- [x] AI assistant on every page (Gemini function calling): plan or change trips, answer questions about the page
- [x] Traditional Chinese and English
- [x] CI with GitHub Actions (unit → integration → E2E)
