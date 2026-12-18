# TP4: Layered Architecture, Generic Repository, and Identity

Decoupled ASP.NET Core 10 MVC implementation enforcing `Controller -> Service -> Repository -> DbContext`, cross-context LINQ queries, ASP.NET Core Identity with roles and User Secrets, and secured movie rental and return workflows.

> [!IMPORTANT]
> Configure the admin seed password in User Secrets (or environment variables) and apply all three EF Core migration histories before starting the app.

> [!NOTE]
> Detailed answers to questions Q1 through Q11, generated SQL outputs, and scenario verification results are documented in [`docs/TP4-CompteRendu.md`](docs/TP4-CompteRendu.md).

## Setup

```bash
docker compose up -d

dotnet user-secrets init
dotnet user-secrets set "AdminSeed:Email" "admin@movierental.local"
dotnet user-secrets set "AdminSeed:Password" "Admin123"

dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

dotnet run
```

## Architecture

| Layer | Namespace | Responsibility |
|---|---|---|
| Controllers | `MovieRental.Controllers` | HTTP routing, model validation, authorization attributes (no `DbContext` references) |
| Services | `MovieRental.Services` | Business logic, LINQ queries, cross-context orchestration, concurrency and ownership checks |
| Repositories | `MovieRental.Repositories` | `IGenericRepository<T, TContext>`, `IMovieRepository`, `IReviewRepository` (MongoDB) |
| Data | `MovieRental.Data` | `CatalogDbContext`, `RentalDbContext`, `AppIdentityDbContext`, `IdentitySeeder` |

## Authorization Rules

| Resource | Access |
|---|---|
| `Movie/Index`, `Movie/Details`, `Movie/ByRelease`, `Movie/Analytics` | Anonymous |
| `Rental/Louer`, `Rental/MesLocations`, `Rental/Details`, `Rental/Rendre` | Authenticated users |
| `Genre/Create`, `Genre/Delete`, `Movie/Create`, `Movie/Edit`, `Movie/Delete`, `Customer/*`, `UserManagement/*` | `Admin` role |
