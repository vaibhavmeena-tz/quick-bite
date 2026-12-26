# QuickBite

The backend of a food ordering platform. Restaurants publish menus, customers place orders, and each
order moves from placed to delivered.

.NET 10, ASP.NET Core, EF Core, PostgreSQL 17, xUnit.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker (Docker
Desktop or Rancher Desktop), with Docker running.

```
docker compose up -d --wait
dotnet run --project src/QuickBite.Api
```

The first start creates the tables and adds sample restaurants, dishes and customers. It also logs
one `fail:` line about `__EFMigrationsHistory`. That is EF Core looking for a table that does not
exist yet, and it only happens on an empty database.

| What | Where |
|---|---|
| Try the API in a browser | http://localhost:5080/scalar/v1 |
| Every story as a ready request, with its refusals | [http/quickbite.http](http/quickbite.http) |
| OpenAPI document | http://localhost:5080/openapi/v1.json |

To stop the database, run `docker compose down`. To also delete its data and start again, run
`docker compose down -v`.

## Test it

```
dotnet test
```

Docker must be running, but `docker compose` is not needed: the integration tests start their own
throwaway PostgreSQL. To run only the fast tests, which need no Docker:

```
dotnet test tests/QuickBite.UnitTests
```

## Which error means what

Every refusal has the same shape (`application/problem+json`) with a `detail` a person can read.

| Status | Meaning | Example |
|---|---|---|
| 400 | Wrong from the request alone, without looking anything up | Quantity 0, the same dish twice, unknown sort |
| 404 | The thing addressed or referred to does not exist | Unknown customer or restaurant |
| 409 | Clashes with the current state | Email already used, cancelling an order that is being prepared |
| 422 | A good request, blocked by a business rule once we looked things up | Restaurant closed, dish unavailable |
| 500 | Our bug. Details go to the log only; the `traceId` links the two | |

**400 or 422?** If the caller could have seen the mistake without knowing our data, it is 400.
Otherwise it is 422. An unknown dish inside an order is therefore 422, listed under `problems`
together with every other dish that cannot be ordered, so the customer can fix them all at once.

## Design note

Four projects, and the arrows point inwards only:

```
Api  ->  Infrastructure  ->  Application  ->  Domain
HTTP     EF Core, SQL        use cases        rules
```

- **The rules live in `Domain`**, in classes that can only be changed through methods such as
  `Order.Place` and `Order.Cancel`. No other code can put an order into a state the rules forbid.
  `Domain` uses no packages, so its tests run in milliseconds.
- **An order copies the dish name and price** when it is placed, and stores its own totals. Nothing
  recalculates them, so a menu change can never change a past bill.
- **Writes and reads take different paths.** A write loads an object, calls a method on it and saves.
  A read goes straight from SQL to the response, because showing data needs no rules. That keeps an
  order page at one query, whether it has 1 dish or 20.
- **The database has the last word when two requests race.** A unique index stops two sign-ups with
  the same email. A row version (PostgreSQL's `xmin`) stops a customer cancelling at the same moment
  the kitchen accepts. The loser gets a 409.
- **The database is upgraded, never recreated.** Sprint 2 only adds columns: old dishes count as not
  vegetarian, old cancelled orders simply have no reason. `UpgradeTests` builds the Sprint 1 database,
  fills it, upgrades it and checks every row.
- **Nothing is ever deleted.** There is no delete endpoint, and foreign keys refuse to remove a
  restaurant, customer or dish that has orders.
- **Left out on purpose:** MediatR, AutoMapper and a generic repository. The handlers are plain
  classes, and at this size those libraries would add more to learn than they would save.

The delivery fee is set in [appsettings.json](src/QuickBite.Api/appsettings.json) under `DeliveryFee`.
The app refuses to start if it is missing.

Three read-only endpoints belong to no story. `GET /api/customers/{id}` is where a sign-up's `Location`
points. `GET /api/restaurants/{id}/orders` and `GET /api/delivery-fee` exist for the separate web app.

## Where to look

| Folder | What is in it |
|---|---|
| `src/QuickBite.Domain` | Entities and rules |
| `src/QuickBite.Application` | One handler per change, the request and response types |
| `src/QuickBite.Infrastructure` | EF Core mapping, migrations, queries |
| `src/QuickBite.Api` | Controllers, error handling, startup |
| `tests/QuickBite.UnitTests` | Rules only |
| `tests/QuickBite.IntegrationTests` | The real API against a real PostgreSQL |

## Changing the database

```
dotnet tool restore
dotnet ef migrations add NameOfChange -p src/QuickBite.Infrastructure -s src/QuickBite.Api -o Persistence/Migrations
```

In Development the API applies new migrations when it starts. On a server, generate a script with
`dotnet ef migrations script --idempotent` and run that during the release.
