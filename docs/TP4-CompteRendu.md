# Compte Rendu TP4 : Architecture en couches, Repository générique et Identity

## Réponses aux questions

### Q1. InvalidOperationException à la résolution du Repository générique

Enregistrer `IGenericRepository<>` avec une implémentation `GenericRepository<T>(DbContext context)` lève une `InvalidOperationException` au démarrage / à la résolution car la solution possède plusieurs `DbContext` concrets (`CatalogDbContext`, `RentalDbContext`, `AppIdentityDbContext`) et aucun `DbContext` générique/abstrait unique enregistré dans le conteneur DI. Le conteneur ne sait donc pas quel contexte injecter dans le constructeur de `GenericRepository<T>`.

Solution retenue : ajouter un second paramètre de type contraint à `DbContext` :

```csharp
public interface IGenericRepository<T, TContext> : IGenericRepository<T>
    where T : class
    where TContext : DbContext
```

Enregistrement : `builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));`.

Justification par rapport à l'alternative (créer un repository spécifique par entité et par contexte, eg. `GenreRepository`, `CustomerRepository`, `MembershipTypeRepository`, `RentalRepository`) :
- L'approche `TContext` conserve un seul code CRUD générique sans duplication tout en rendant la frontière de base explicite au point d'injection (`IGenericRepository<Rental, RentalDbContext>`).
- Les repositories spécifiques (`IMovieRepository`) restent réservés aux entités qui nécessitent des méthodes dédiées (eg. `GetAvailableAsync()` avec eager loading du `Genre`).

### Q2. Où appeler `SaveChangesAsync()` ?

Dans une architecture EF Core en couches, `SaveChangesAsync()` doit être appelé dans la couche **Service** (ou dans un Unit of Work dédié), jamais après chaque appel `Add`/`Update`/`Remove` dans le repository.

- Si le repository appelle `SaveChangesAsync()` dans chaque méthode, il devient impossible de regrouper plusieurs modifications sur un même contexte dans une seule transaction atomique.
- Ici, `CatalogDbContext` et `RentalDbContext` implémentent déjà chacun le pattern Unit of Work (et Change Tracker). Le service orchestre les écritures et appelle `SaveChangesAsync()` au moment métier opportun (y compris la gestion de la concurrence optimiste et de la compensation entre bases dans `RentalService`).
- Une classe `UnitOfWork` supplémentaire n'apporterait de valeur que si plusieurs repositories partageant le même `DbContext` devaient valider ensemble un lot d'opérations via un `CommitAsync()` unique.

### Q3. Pourquoi `IReviewRepository` ne doit pas hériter de `IGenericRepository<T>`

`IGenericRepository<T>` est conçu autour du modèle EF Core :
- il expose `IQueryable<T> Query()` destiné au traducteur LINQ-to-SQL d'EF Core (avec `Include`, `AsNoTracking`, suivi d'état) ;
- il suppose un `Update(T)` basé sur un Change Tracker et un `GetByIdAsync(object id)` relationnel.

`ReviewRepository` cible MongoDB via `IMongoCollection<Review>` (documents BSON, identifiants `ObjectId`, pipeline d'agrégation `$match`/`$group`). Le faire hériter de `IGenericRepository<Review>` violerait le principe de ségrégation des interfaces (ISP) en exposant des opérations non supportées ou sémantiquement incompatibles.

### Q4. Requête cross-context dans `IRentalService.GetRentalHistoryAsync`

Une requête LINQ `join` directe entre `Rental` (`RentalDbContext`, `rental.db`) et `Movie` (`CatalogDbContext`, `catalog.db`) ne peut pas être traduite en un seul SQL car les deux `DbSet` appartiennent à deux `DbContext` distincts pointant sur deux connexions / bases séparées. EF Core ne génère du SQL qu'à l'intérieur d'un unique `DbContext`.

Stratégie en deux requêtes adoptée (sans problème N+1) dans `RentalService.MapRentalsWithTitlesAsync` :
1. Requête 1 (`RentalDbContext`) : charger les locations du client triées par date décroissante, puis extraire les `MovieId` distincts.
2. Requête 2 groupée (`CatalogDbContext`) : `Where(m => movieIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Name)`.

Cela ramène le coût à **2 requêtes constantes** quel que soit le nombre de locations, évitant d'exécuter `1 + N` requêtes SQL dans une boucle.

### Q5. Durée de vie : `MovieService` en Singleton (Captive Dependency)

En enregistrant `IMovieService` en `Singleton` dans `Program.cs`, l'application échoue dès le démarrage avec :

```text
System.AggregateException: Some services are not able to be constructed
(Error while validating the service descriptor 'ServiceType: MovieRental.Services.IMovieService Lifetime: Singleton ImplementationType: MovieRental.Services.MovieService':
Cannot consume scoped service 'MovieRental.Repositories.IMovieRepository' from singleton 'MovieRental.Services.IMovieService'.)
```

Explication (Captive Dependency) : `MovieService` dépend d'`IMovieRepository`, qui dépend lui-même de `CatalogDbContext` (enregistré `Scoped`, soit une instance par requête HTTP). En environnement `Development`, `ValidateScopes` détecte qu'un `Singleton` tente de capturer un service `Scoped` et bloque le démarrage. Sans cette validation, une seule instance de `CatalogDbContext` serait retenue pour toute la durée de vie du processus, provoquant des données obsolètes dans le Change Tracker et des erreurs de concurrence / thread-safety entre requêtes simultanées.

### Q6. Choix du contexte Identity et absence de FK sur `CustomerId`

Choix retenu : un troisième contexte dédié `AppIdentityDbContext` (`identity.db`).
- `CatalogDbContext` reste responsable uniquement du catalogue (`Movie`, `Genre`).
- `RentalDbContext` reste responsable du domaine location (`MembershipType`, `Customer`, `Rental`).
- `AppIdentityDbContext` isole les tables de sécurité ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`, etc.).

`ApplicationUser.CustomerId` est une référence logique nullable (`int?`) sans contrainte `FOREIGN KEY` SQL parce qu'une clé étrangère SQL ne peut pas traverser deux bases de données séparées (`identity.db` et `rental.db`).

### Q7. Inversion `app.UseAuthorization()` avant `app.UseAuthentication()`

Comportement observé : l'application démarre sans exception, mais toute route protégée par `[Authorize]` (comme `/Rental/MesLocations`) redirige continuellement vers `/Identity/Account/Login` même après connexion réussie.

Explication : `AuthorizationMiddleware` s'exécute avant que `AuthenticationMiddleware` n'ait lu et validé le cookie `.AspNetCore.Identity.Application`. `HttpContext.User` reste donc un utilisateur anonyme lors du contrôle d'autorisation, ce qui déclenche le Challenge vers la page de login à chaque requête.

### Q8. Inscription liée au client sur deux bases

Lors de l'inscription, l'utilisateur (`AspNetUsers` dans `identity.db`) et le client (`Customers` dans `rental.db`) sont écrits dans deux bases différentes. Si la création du `Customer` échoue après `CreateAsync(user)`, l'utilisateur existerait avec `CustomerId = null` (état incohérent).

Deux stratégies :
1. Compensation : en cas d'échec de création du `Customer` ou de mise à jour de `CustomerId`, supprimer le `Customer` éventuel puis supprimer l'`ApplicationUser` (`_userManager.DeleteAsync(user)`).
2. Création paresseuse (lazy) : laisser l'inscription réussir avec `CustomerId = null` et créer le `Customer` à la première location.

Implémentation retenue : combinaison des deux. `RegisterModel.OnPostAsync` crée immédiatement les deux enregistrements avec compensation en cas d'erreur (garantissant un état cohérent dès l'inscription), et `RentalService.EnsureCustomerForUserAsync` assure une création paresseuse de secours si un compte (eg. Admin seedé) n'a pas encore de `CustomerId`.

### Q9. Comportement HTTP sur `[Authorize(Roles = "Admin")]`

Observations sur `/Genre/Create` :
- Utilisateur anonyme : `HTTP/1.1 302 Found` avec en-tête `Location: http://localhost:5059/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` (Challenge cookie Identity, équivalent conceptuel de `401 Unauthorized` pour une API).
- Utilisateur authentifié avec le rôle `Customer` (sans rôle `Admin`) : `HTTP/1.1 302 Found` avec en-tête `Location: http://localhost:5059/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate` (Forbid cookie Identity menant à la vue `AccessDenied` / erreur `403 Forbidden`).

### Q10. Concurrence à la location (`[ConcurrencyCheck]`)

Scénario sans protection : deux clients ouvrent simultanément la fiche d'un film disponible (`IsAvailable == true`) et cliquent sur « Louer » au même moment. Les deux requêtes lisent `IsAvailable == true`, mettent `IsAvailable = false` et exécutent un `UPDATE Movies SET IsAvailable = 0 WHERE Id = @id`. Les deux mises à jour réussissent et deux lignes `Rental` sont créées pour le même film.

Protection implémentée : `[ConcurrencyCheck]` sur `Movie.IsAvailable`. EF Core génère :

```sql
UPDATE "Movies" SET "IsAvailable" = 0 WHERE "Id" = @id AND "IsAvailable" = 1;
```

Comportement attendu : la première requête modifie 1 ligne et réussit. La seconde trouve 0 ligne correspondante (`IsAvailable` est déjà `0`), EF Core lève `DbUpdateConcurrencyException`, `RentalService` l'intercepte avant l'insertion dans `RentalDbContext` et retourne le message métier : *Conflit de concurrence : ce film vient d'être loué par un autre utilisateur.*

### Q11. Faille sur `RentalController.Details(int id)` et correction

Faille : si `Details(int id)` recherchait simplement la location par `id` sans contrôler le propriétaire, tout client connecté pourrait lire les locations d'un autre client en incrémentant `id` dans `/Rental/Details/{id}`.

Classe de vulnérabilité : **IDOR** (*Insecure Direct Object Reference*), relevant de **Broken Object Level Authorization (BOLA)** / OWASP A01 (`Broken Access Control`).

Correction côté service (`RentalService.GetRentalDetailsForUserAsync`) :

```csharp
if (!isAdmin && rental.CustomerId != user?.CustomerId)
    return (null, true);
```

Lorsque `IsForbidden` vaut `true`, `RentalController.Details` retourne `Forbid()` (redirection vers `AccessDenied`). Le même contrôle s'applique à l'action `Rendre`.

---

## SQL généré (Requête n°4 et comparatif `ToList()`)

Appel testé : `/Movie/Analytics?genreId=3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c&page=1&pageSize=2`

### Version différée (pagination en SQL)

```sql
.param set @genreId_Value '3F2B8C4E-5A1D-4E7B-9C60-1D2E3F4A5B6C'
.param set @p2 2
.param set @p 0

SELECT "m0"."Id", "m0"."Name", "m0"."Year", "m0"."Month", "g"."Name" AS "GenreName", "m0"."IsAvailable"
FROM (
    SELECT "m"."Id", "m"."GenreId", "m"."IsAvailable", "m"."Month", "m"."Name", "m"."Year"
    FROM "Movies" AS "m"
    WHERE "m"."IsAvailable" AND "m"."GenreId" = @genreId_Value
    ORDER BY "m"."Name"
    LIMIT @p2 OFFSET @p
) AS "m0"
INNER JOIN "Genres" AS "g" ON "m0"."GenreId" = "g"."Id"
ORDER BY "m0"."Name"
```

La pagination (`Skip`/`Take`) apparaît dans la sous-requête `"m0"` via `LIMIT @p2 OFFSET @p` (`LIMIT 2 OFFSET 0`), appliquée après le filtrage `WHERE` et le tri `ORDER BY` directement côté SQLite, avant la jointure finale sur `Genres`.

### Version avec `ToList()` placé trop tôt (exécution immédiate)

```sql
SELECT "m"."Id", "m"."GenreId", "m"."IsAvailable", "m"."Month", "m"."Name", "m"."Year", "g"."Id", "g"."Name"
FROM "Movies" AS "m"
INNER JOIN "Genres" AS "g" ON "m"."GenreId" = "g"."Id"
```

Avec `ToList()` appelé avant `Where`/`OrderBy`/`Skip`/`Take`, toute la table `Movies` jointe à `Genres` est rapatriée en mémoire .NET (aucun `WHERE`, `LIMIT` ou `OFFSET` en SQL), et le filtrage / tri / pagination s'effectue ensuite côté client en LINQ to Objects.

---

## Vérification Identity (`identity.db`)

Tables générées par la migration `InitialIdentity` :
- `AspNetRoles`, `AspNetRoleClaims`, `AspNetUsers`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`, `__EFMigrationsHistory`, `__EFMigrationsLock`.
- Colonne ajoutée sur `AspNetUsers` : `City` (`TEXT`, `NOT NULL`), `CustomerId` (`INTEGER`, `NULL`).

---

## Scénarios validés (Partie III)

| N | Scénario | Résultat observé |
|---|---|---|
| 1 | Anonyme ouvre `/Movie` | Liste affichée, aucun lien « Mes locations » dans la barre de navigation |
| 2 | Anonyme tente `/Rental/MesLocations` | Redirection `302` vers `/Identity/Account/Login` |
| 3 | Inscription avec ville | `ApplicationUser` (`identity.db`) + `Customer` (`rental.db`) créés et liés via `CustomerId` |
| 4 | Client loue un film disponible | `Rental` créé, `Movie.IsAvailable` passe à `false`, redirection vers `MesLocations` |
| 5 | Même client loue le même film | Refus avec message métier : *« Ce film n'est pas disponible à la location. »* |
| 6 | Client tente `/Genre/Create` | Redirection `302` vers `/Identity/Account/AccessDenied` |
| 7 | Admin crée un genre | Succès (`Genre` ajouté en base) |
| 8 | Admin ouvre `/UserManagement` | E-mails, villes (`City`), rôles et `CustomerId` affichés |
| + | Client tente `/Rental/Details/{id}` d'un autre client | Bloqué par contrôle de propriété dans `RentalService` (`Forbid()` -> `AccessDenied`) |
| + | Client clique « Rendre » sur sa location | `ReturnedAt` renseigné dans `rental.db` et `Movie.IsAvailable` repasse à `true` |

---

## Ce qui n'a pas marché et comment je l'ai résolu

1. **Conflit de résolution DI sur `IGenericRepository<>`** : l'enregistrement direct de `GenericRepository<T>` avec `DbContext` a échoué à cause de la présence de plusieurs contextes (`CatalogDbContext`, `RentalDbContext`, `AppIdentityDbContext`). Résolu en paramétrant l'interface et l'implémentation par `TContext` (`IGenericRepository<T, TContext>`).
2. **Historique de migrations fragmenté entre TP2 et TP3/TP4** : la migration de `Genre.Id` (`int` vers `Guid`) et le renommage d'`ApplicationDbContext` vers `CatalogDbContext` laissaient d'anciens snapshots incompatibles dans `Migrations/`. Résolu en repartant d'un historique propre par contexte (`Migrations/Catalog`, `Migrations/Rental`, `Migrations/Identity`).
3. **Absence de retour de film après location** : une fois les films seedés loués, ils restaient définitivement indisponibles. Résolu en ajoutant `Rental.ReturnedAt` (`AddReturnedAt` sur `RentalDbContext`) et l'action `POST /Rental/Rendre/{id}` avec contrôle de propriété et compensation inter-bases.
