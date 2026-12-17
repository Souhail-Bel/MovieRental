# TP3: Multi-Context Relations, Seeding, and Cross-DB Consistency

Extends the catalog and rental contexts with Fluent API constraints, JSON and `HasData` seeding, `Customer` management, cross-database rentals with compensating actions, and MongoDB rating aggregation.

> [!IMPORTANT]
> Run migrations separately for both `DbContext` instances (`--context` is required whenever multiple contexts exist in one project).

## Setup

```bash
docker compose up -d
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

## Architecture Highlights

| Store | Context / Service | Responsibility |
|---|---|---|
| `catalog.db` | `ApplicationDbContext` | `Genre` (`Guid` PK seeded from `genres.json`) and `Movie` |
| `rental.db` | `RentalDbContext` | `MembershipType`, `Customer`, and `Rental` (`MovieId` logical link) |
| MongoDB (`MovieReviews`) | `ReviewService` | Semi-structured `Review` documents and `$group` average rating |

## Key Concepts

- Context isolation: `Rental.MovieId` is a logical integer reference rather than a SQL foreign key because `ApplicationDbContext` and `RentalDbContext` target separate databases.
- `Include` vs `Select`: `CustomerController.Index` logs both queries via `ToQueryString()`. `Select` projects only needed columns into `CustomerListItemViewModel`, avoiding unused columns while `AsNoTracking()` skips change tracker snapshots on read-only queries.
- Cross-DB consistency: `RentalService` marks `Movie.IsAvailable` with `[ConcurrencyCheck]` (`DbUpdateConcurrencyException` prevents double-renting) and reverts `IsAvailable` in a catch block if inserting into `rental.db` fails.
- Seeding rules: `HasData` requires explicit primary keys and foreign keys (never navigation properties or `Guid.NewGuid()`), and each `DbContext` seeds only its own tables.
