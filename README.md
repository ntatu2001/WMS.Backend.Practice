# WMS.Backend.Practice

Backend Web API for a Warehouse Management System (WMS), built with ASP.NET Core 8 as a practice project.

## Features

- **Master data:** warehouses, locations, material classes, materials, employees, customers, suppliers
- **Stock:** material lots and sub-lots, moves between locations, server-generated lot numbers
- **Operations:** inventory receipts, inventory issues, stock takes
- **Tracking:** inventory logs and stock location history
- **Dashboard:** overview statistics with realtime updates over SignalR
- **Security:** JWT access and refresh tokens, with the roles `Admin`, `Manager` and `Staff`

## Tech stack

ASP.NET Core 8, Entity Framework Core 8, PostgreSQL (Npgsql), MediatR (CQRS), AutoMapper, ASP.NET Core Identity, SignalR, Swagger.

## Project structure

| Project | Responsibility |
|---|---|
| `WMS.Practice.APIs` | Controllers, startup and DI, SignalR, EF migrations |
| `WMS.Practice.Application` | Commands, queries, DTOs, application services |
| `WMS.Practice.Infrastructure` | `DbContext`, EF configurations, repositories, Identity |
| `WMS.Practice.Domain` | Aggregates, domain events, repository interfaces |

## Getting started

### Prerequisites

- .NET 8 SDK
- PostgreSQL 16, with the password stored in `%APPDATA%\postgresql\pgpass.conf` (Windows) or `~/.pgpass` as `localhost:5432:WarehouseDatabase:postgres:<password>`
- EF Core CLI: `dotnet tool install --global dotnet-ef`

### Setup

1. Clone the repository.

   ```bash
   git clone https://github.com/ntatu2001/WMS.Backend.Practice.git
   cd WMS.Backend.Practice
   ```

2. Check `ConnectionStrings:DefaultConnection` in `WMS.Practice.APIs/appsettings.json`, then set your own JWT signing key (at least 32 bytes). It is a secret, so it is stored outside the repository and the API does not start without it.

   ```bash
   dotnet user-secrets set "Jwt:SigningKey" "<random secret>" --project WMS.Practice.APIs
   ```

   User secrets are read only in the Development environment. Elsewhere, set the `Jwt__SigningKey` environment variable.

3. Create the database.

   ```bash
   dotnet ef database update --project WMS.Practice.APIs --startup-project WMS.Practice.APIs
   ```

4. Run the API.

   ```bash
   dotnet run --project WMS.Practice.APIs --launch-profile http
   ```

The API listens on `http://localhost:5037`. Swagger UI is at `/swagger` in Development.

### Accounts

All endpoints require a signed-in user, except `Login`, `Refresh` and `Logout` under `WarehouseAPI/Auth`.

The application creates the three roles on startup but **no user accounts**. New users are created through `POST WarehouseAPI/Auth/CreateUser`, which requires an `Admin` token and an existing employee. On a new database, the first `Admin` therefore has to be set up manually.

## Deploying to Render

The `Dockerfile` at the repository root builds the API. Create a PostgreSQL database and a Web Service with the **Docker** runtime in the same region, then set these environment variables on the service:

| Variable | Value |
|---|---|
| `ConnectionStrings__DefaultConnection` | `Host=<host>;Port=5432;Database=<database>;Username=<user>;Password=<password>`, using the values of the database. Npgsql does not accept the `postgresql://` URL form. |
| `Jwt__SigningKey` | A random secret of at least 32 bytes. The service does not start without it. |

The database must have its tables **before** the service starts, because the application creates the roles on startup. Either restore a dump of an existing database with `pg_restore`, or run `dotnet ef database update` with `ConnectionStrings__DefaultConnection` set to the external address of the database.

### Automatic deploys

Set these in the settings of the Web Service:

| Setting | Value | Effect |
|---|---|---|
| Auto-Deploy | `After CI Checks Pass` | A commit on `main` is deployed only when its GitHub checks succeed. |
| Health Check Path | `/health` | A new version receives traffic only after it answers, and an instance that stops answering is restarted. |

`GET /health` needs no token and returns `Healthy`. It shows that the API is running, not that the database is reachable.

Migrations are **not** applied by a deploy. Before merging a change that adds one, back up the database with `pg_dump`, then run `dotnet ef database update` against it.

Notes:

- Swagger is only available in the Development environment.
- The SignalR hub only accepts the origins listed in the `WmsCors` policy in `Program.cs`: the local frontend and `https://wms-web-app-sandy.vercel.app`. Add any other frontend domain there.

## Documentation

- [API guide for frontend](UserGuide/API_Guide_For_Frontend.md)
- [Authentication and authorization](UserGuide/Authentication_Authorization_Guide.md)
- [Role requirements](UserGuide/Role_Authorization_Requirements.md)
- [Pagination of entries](UserGuide/Entries_Pagination_API.md)
- [Moving material sub-lots](UserGuide/MoveMaterialSubLot_API.md)
- [Realtime overview with SignalR](UserGuide/Realtime_Overview_SignalR_Guide.md)

Some documents and code comments are written in Vietnamese.

## Development notes

Run the integration tests with `dotnet test WMS.Practice.Tests`. They need a local PostgreSQL server, use a separate `WarehouseDatabase_Test` database, and are skipped when no server is reachable.

CI runs the build, the tests, a check for model changes without a migration, and a Docker image build on every pull request to `main`.

Some migrations rewrite existing data and cannot be reverted. Back up the database before applying them.
