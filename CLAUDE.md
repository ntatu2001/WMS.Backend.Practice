# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

ASP.NET Core 8 Web API backend for a Warehouse Management System (WMS). SQL Server (local `SQLEXPRESS`, database `WarehouseDatabase`) through EF Core 8, CQRS through MediatR, JWT auth through ASP.NET Core Identity, and SignalR for realtime Dashboard updates. The repo has no test project.

## Commands

```bash
dotnet build WMS.Practice.sln
dotnet run --project WMS.Practice.APIs --launch-profile http     # http://localhost:5037, Swagger at /swagger (Development only)

# EF Core migrations: the migrations assembly is WMS.Practice.APIs (set in Program.cs), and the DbContext lives in Infrastructure
dotnet ef migrations add <Name> --project WMS.Practice.APIs --startup-project WMS.Practice.APIs
dotnet ef database update --project WMS.Practice.APIs --startup-project WMS.Practice.APIs
```

There is no test project and no lint/format config, so `dotnet build` is the only automated check. Role seeding runs before the host starts, so `dotnet run` needs a reachable, migrated database.

`backfill_stock_location_history.sql` at the repo root is a manual, idempotent T-SQL script. It is not part of the EF migrations.

Some migrations change or backfill existing data, for example `BackfillLotNumbersToNewFormat`. Before applying one of these, the developer takes a `.bak` backup into `DB_Backups/`.

## Architecture

There are four projects. References run APIs → Application → Infrastructure → Domain. Application references Infrastructure directly, which is unusual, so handlers can use infrastructure types.

- **Domain** (`WMS.Practice.Domain`): aggregates under `AggregateModels/<X>Aggregate/` (Storage, Person, Material, InventoryReceipt, InventoryIssue, StockTake, InventoryLog), repository interfaces under `InterfaceRepositories/`, enums, and domain events. Entities derive from `SeedWork/Entity` (int `Id` plus a domain-event list) and implement `IAggregateModel`. Most entities also have a string business key, such as `LotNumber`, `MaterialSubLotId`, or `WarehouseId`, and that key is what the API uses. State changes go through constructors and methods (for example `MaterialLot.AddSubLot`), not public setters.
- **Infrastructure** (`WMS.Practice.Infrastructure`): `WMSDbContext` is an `IdentityDbContext<AppUser, AppRole>` and also the `IUnitOfWork`. It has one `IEntityTypeConfiguration` per entity under `EFConfigurations/`, and each configuration is registered manually in `OnModelCreating`. Repositories inherit `BaseRepository`, which exposes `UnitOfWork`. Identity, `RefreshToken`, and `TokenService` live here too.
- **Application** (`WMS.Practice.Application`): `Commands/<Area>/<Entity>/` and `Queries/<Area>/<Entity>/`, with each request and its handler in separate files (`XCommand.cs` and `XCommandHandler.cs`). DTOs live in `DTOs/`, and a single AutoMapper profile in `Mapping/ModelToViewModelProfile.cs` maps them. Cross-cutting logic lives in `Services/`: inventory logging, location capacity, overview statistics, and the lot-number generator. Custom exceptions live in `Exceptions/`.
- **APIs** (`WMS.Practice.APIs`): thin controllers under `Controllers/<Area>Controllers/` with routes `WarehouseAPI/[controller]/<ActionName>`. Each action builds a command or query and returns `RequestAsync(...)` from `ApiControllerBase`. That method catches every exception and returns `400` with an `ErrorResponse`, so handlers report errors by throwing (`EntityNotFoundException`, `DuplicateRecordException`, and so on). The APIs project also contains `Program.cs`, which holds all DI registration, plus `Identity/IdentitySeeder.cs`, which seeds only the roles (Admin, Manager, Staff), not users, on startup, the `Realtime/` SignalR code, and the EF `Migrations/`.

### Key flows and conventions

- **Write path:** a handler builds or changes aggregates, calls `repo.Create/Update/Delete`, and then calls `repo.UnitOfWork.SaveEntitiesAsync()`. `SaveEntitiesAsync` dispatches domain events through MediatR *before* `SaveChangesAsync`. As a result, `INotificationHandler`s in `Application/DomainEventHandlers/`, such as the one that creates `InventoryLog` rows, add entities to the same context and save in the same transaction.
- **Queries** go through repositories and AutoMapper. Paged queries use `Queries/Query` (`Page`, `ItemsPerPage`) and return `QueryResult<T>`. Time-filtered dashboard queries use `TimeRangeQuery` with `TimeRangeOption`. Handlers sometimes call other queries through `_mediator.Send`.
- **Enums arrive as strings** in commands and are parsed with `.ParseEnum<T>()` (`Application/Extensions/EnumParsingExtensions.cs`). Business dates use `.ToVietNamTime()`.
- **Adding a repository or service:** add the interface in Domain (or Application for services), add the implementation, and register it manually in `Program.cs`. Nothing is scanned automatically except MediatR handlers and AutoMapper profiles.
- **Adding an entity:** add the `DbSet` and its `ApplyConfiguration(...)` line in `WMSDbContext`, then add a migration.
- **Global usings:** each project has a `GlobalUsings.cs`, and source files mostly have no `using` lines. When you add a namespace, add a `global using` to the right project's `GlobalUsings.cs`.
- **Auth:** `FallbackPolicy` requires an authenticated user on every endpoint. Endpoints that need a role use `[Authorize(Roles = "Manager,Admin")]` and similar attributes. See `UserGuide/Role_Authorization_Requirements.md`.
- **Lot numbers** are generated on the server by `LotNumberGenerator` in the format `{WarehouseMaterialClassPrefix}{yyMMdd}-{seq:D2}`. The sequence comes from a `LotCounter` row per prefix and date, so clients do not send a lot number when creating a lot.
- **SQL Server specifics:** the code is tied to SQL Server through `LotCounterRepository` (raw `MERGE ... WITH (HOLDLOCK)`) and the T-SQL in the `BackfillLotNumbersToNewFormat` migration.

### Realtime (SignalR)

The hub is at `/WarehouseAPI/hubs/overview` and is restricted to the Admin role. The JWT arrives through the `access_token` query string, which is accepted only on hub paths. The hub uses the `WmsCors` policy, which allows Vite origins 5173 and 4173 with credentials, while REST uses `AllowAll`. HTTPS redirection is skipped for hub paths.

Updates are triggered only by the singleton `OverviewChangeInterceptor`, an EF `SaveChangesInterceptor`. It works in two phases:
1. `SavingChanges` collects change reasons from the ChangeTracker, using a map of watched entity class names.
2. `SavedChanges` pushes those reasons to the singleton `OverviewChangeDebouncer`, which broadcasts `overviewChanged`.

The two phases are needed because entry states have already been reset when `SavedChanges` runs. If you add an entity that affects dashboard numbers, add it to the `Watched` map. `IOverviewNotifier` is registered but not used yet.

## Documentation

`UserGuide/` holds the frontend-facing API contracts: the main API guide, auth, pagination, sub-lot moves, and the SignalR guide. When you change an endpoint's shape, update `UserGuide/API_Guide_For_Frontend.md`. Code comments and some docs are partly in Vietnamese.
