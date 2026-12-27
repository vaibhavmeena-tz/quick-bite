# QuickBite

A food ordering platform. Restaurants publish menus, customers place orders, and each order moves from
placed to delivered.

| Folder | What is in it |
|---|---|
| [backend](backend) | The API: .NET 10, ASP.NET Core, EF Core, PostgreSQL 17, xUnit |
| [frontend](frontend) | The web app: React 19, TypeScript, Vite, TanStack Query |
| [docs](docs) | The assignment, the design, and what was built in which order |

**Status:** all 16 stories (US-01 to US-16) are done, in the API and in the web app. The assignment asks
only for the backend, which works without the web app.

## What you need

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Docker Desktop or Rancher Desktop, running
- [Node.js](https://nodejs.org) 22.12 or later, only for the web app

## Run the API

From this folder:

```
docker compose up -d --wait
dotnet run --project backend/src/QuickBite.Api
```

| What | Where |
|---|---|
| Try the API in a browser | http://localhost:5080/scalar/v1 |
| Every story as a ready request, with its refusals | [backend/QuickBite.http](backend/QuickBite.http) |
| OpenAPI document | http://localhost:5080/openapi/v1.json |

The first start creates the tables and adds 6 restaurants, 32 dishes and 3 customers. It also logs one
`fail:` line about `__EFMigrationsHistory`. That is EF Core looking for a table that does not exist yet,
and it only happens on an empty database.

The titles in `QuickBite.http` end with the status code to expect. Open the file in Visual Studio, Rider,
or VS Code with the REST Client extension, and send the requests from top to bottom.

| To | Do this |
|---|---|
| Stop the API | Press `Ctrl+C` |
| Stop the database and keep its data | `docker compose down` |
| Start again with an empty database | `docker compose down -v`, then the two commands above |

PostgreSQL listens on port **5433**, so it does not clash with one already installed on your machine.

**Upgrading** needs no extra step. When a newer version starts, it adds the missing tables and columns to
the database you already have, and keeps every row. This happens by itself in Development only.

## Run the web app

Leave the API running. In a second terminal:

```
cd frontend
npm install
npm run dev
```

Open http://localhost:5173. There is no login: under **Who is ordering?**, sign up or continue as
customer 1, 2 or 3 from the sample data.

## Run the tests

Backend, from the `backend` folder:

| Command | What it checks | Needs |
|---|---|---|
| `dotnet test` | Everything | Docker running |
| `dotnet test tests/QuickBite.UnitTests` | Rules only, in seconds | Nothing |

The integration tests start their own throwaway PostgreSQL and never touch your data.

Web app, from the `frontend` folder:

| Command | What it checks | Needs |
|---|---|---|
| `npm test` | The bill's arithmetic and the error handling | Nothing |
| `npm run build` | Types, then a production build | Nothing |
| `npm run e2e` | Clicks through the real app in a browser, against the real API | The API running, and Microsoft Edge |

The browser tests do add restaurants and customers to your local database.

## Settings

In [appsettings.json](backend/src/QuickBite.Api/appsettings.json). Restart the API after a change.

| Setting | Default | Meaning |
|---|---|---|
| `DeliveryFee:Amount` | 40 | Delivery fee in rupees |
| `DeliveryFee:FreeFrom` | 500 | Delivery is free when the dishes cost this much or more |

The API refuses to start if either is missing. Orders already placed keep the fee they were charged.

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
- **An order copies the dish name and price** when it is placed, and stores its own totals. A menu
  change can never change a past bill.
- **Writes and reads take different paths.** A write loads an object, calls a method on it and saves.
  A read goes straight from SQL to the response, because showing data needs no rules. That keeps an
  order page at one query, whether it has 1 dish or 20.
- **The database has the last word when two requests race.** A unique index stops two sign-ups with the
  same email. A row version stops a customer cancelling at the moment the kitchen accepts. The loser
  gets a 409.
- **The database is upgraded, never recreated.** Sprint 2 only adds columns.
  [UpgradeTests](backend/tests/QuickBite.IntegrationTests/UpgradeTests.cs) builds the Sprint 1 database,
  fills it, upgrades it and checks every row.
- **Nothing is ever deleted.** There is no delete endpoint, and foreign keys refuse to remove a
  restaurant, customer or dish that has orders.

## Read more

- [Assignment](docs/assignment.md): the 16 stories and their rules
- [Design](docs/specs/quickbite-design.md): data model, endpoints, decisions and diagrams
- [Web app design](docs/specs/ui-design.md): screens, colours and shared parts
- [Build steps](docs/build-steps.md): what was built in which order, and how to add a migration
