# TP2: Entity Framework Core, CRUD, and MongoDB

Code First persistence using EF Core 10 with two isolated SQLite contexts (`ApplicationDbContext` and `RentalDbContext`), full MVC CRUD, sorting and pagination, and MongoDB storage for movie reviews.

> [!IMPORTANT]
> Start MongoDB via Docker and apply both EF Core migration histories before running the app.

## Setup

```bash
docker compose up -d
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

## Database Contexts

| Context | Store | Entities | Migrations Path |
|---|---|---|---|
| `ApplicationDbContext` | `catalog.db` | `Movie`, `Genre` | `Migrations/Catalog` |
| `RentalDbContext` | `rental.db` | `Customer`, `Rental` | `Migrations/Rental` |
| `ReviewService` | MongoDB (`MovieReviews`) | `Review` | - |

## SQL vs NoSQL Notes

- Schema: SQLite enforces a fixed relational schema (`Movies`, `Genres`) via migrations. MongoDB stores flexible JSON/BSON documents, allowing optional fields and embedded `Tags` arrays without join tables.
- Transactions: Relational updates inside a single `DbContext` are ACID-atomic. MongoDB focuses on single-document atomicity, and cross-database updates between SQLite and MongoDB do not share one transaction.
- Tooling and migrations: EF Core tracks schema evolution through `dotnet ef migrations` and `__EFMigrationsHistory`. MongoDB requires no migration files; schema evolution is handled in C# serialization attributes.

> [!NOTE]
> `Genre` and `Movie` seed records are managed through `HasData` in `ApplicationDbContext.OnModelCreating`.
