# Økolariet

A CMS and a touchscreen guest app for Økolariet's waste sorting exhibition.
3rd semester exam project, Datamatiker, UCL Vejle (DMVE251, autumn 2026).

- **GuestClient**: Blazor WebAssembly on the touchscreen. Anonymous guests read pages and play the sorting game.
- **CmsClient**: Blazor WebAssembly for staff. Editors log in, edit a draft and publish it as a new version.
- **Api**: ASP.NET Core Minimal API (.NET 10), EF Core, SQL Server, JWT.

Start with [`architecture.md`](architecture.md) (the map), [`openapi.yaml`](openapi.yaml) (the API contract) and [`docs/adr/`](docs/adr) (why we decided what we did).

## Run the app with Docker

Requires Docker Desktop.

```bash
cp .env.example .env
```


The example values in `.env.example` work for local development. Do not use them anywhere else.


```bash
docker compose up --build
```

| Service | URL |
|---|---|
| GuestClient | http://localhost:5000 |
| CmsClient | http://localhost:5001 |
| Api | http://localhost:8080 |
| OpenAPI document | http://localhost:8080/openapi/v1.json |

The API runs in `Development` (set in `docker-compose.yml`), so it migrates the database and seeds test data on startup.


## Test login (development only)

| Email | Password |
|---|---|
| admin@oekolariet.test | Udvikling123! |

Seeded by `DevelopmentSeeder`. It never runs outside `Development`.

## Tests

Requires .NET 10 SDK and Docker running (the API tests start their own SQL Server with Testcontainers).

```bash
dotnet test
```

| Project | What it tests |
|---|---|
| `Oekolariet.Domain.Tests` | Business rules in the aggregates |
| `Oekolariet.Application.Tests` | `LoginHandler` with mocked dependencies (Moq) |
| `Oekolariet.Infrastructure.Tests` | JSON converters for the content column |
| `Oekolariet.Api.Tests` | The API end to end through `WebApplicationFactory`, incl. auth and ETag/If-Match concurrency |

CI (`.github/workflows/ci.yaml`) builds and runs all tests on every push and PR to `main`.

## Group

Lena, Mona, Sofia, Nicolai
