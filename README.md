# TP1: ASP.NET Core MVC and Routing

Introduction to ASP.NET Core 10 MVC using in-memory data, attribute and conventional routing, route constraints, and ViewModels.

> [!NOTE]
> This branch uses static lists inside `MovieController` with no database dependency.

## Build & Run

```fish
dotnet build
dotnet run
```

## Implemented Routes

| Route | Action | Purpose |
|---|---|---|
| `/Movie` or `/Movie/Index` | `Index` | Centered movie catalog table |
| `/Movie/Details/{id}` | `Details` | Displays `MovieCustomerViewModel` |
| `/Movie/Edit/{id}` | `Edit` | Returns `Test Id {id}` |
| `/Movie/released/{year}/{month?}` | `ByRelease` | Enforces 4-digit year and month `1..12` |
| `/Movie/CustomerDetails/{id}` | `CustomerDetails` | Lookup in static customer list |
