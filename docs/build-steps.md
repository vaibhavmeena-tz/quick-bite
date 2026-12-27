# Build steps

What was built, in order. Each step ended with passing tests and a commit, so `git log --oneline` tells
the same story and `git show <commit>` shows the code of one step.

| Step | Stories | What was added | What to look at |
|---|---|---|---|
| 1. Setup | | Solution, four projects, two test projects, PostgreSQL in Docker | [DependencyRuleTests](../backend/tests/QuickBite.UnitTests/Architecture/DependencyRuleTests.cs): fails if a project points outwards |
| 2. Restaurants | US-01 to US-04 | The first entity, error handling, paging | [GlobalExceptionHandler](../backend/src/QuickBite.Api/ErrorHandling/GlobalExceptionHandler.cs), [PagingExtensions](../backend/src/QuickBite.Infrastructure/Persistence/Queries/PagingExtensions.cs) |
| 3. Menus | US-05 to US-08 | Dishes, filters, sorting | [Dish](../backend/src/QuickBite.Domain/Dishes/Dish.cs) |
| 4. Customers | US-09 | Sign-up, unique email | [CustomerConfiguration](../backend/src/QuickBite.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs) |
| 5. Orders | US-10, US-11 | Placing and viewing an order, delivery fee | [Order](../backend/src/QuickBite.Domain/Orders/Order.cs), [PlaceOrderTests](../backend/tests/QuickBite.IntegrationTests/PlaceOrderTests.cs) |
| 6. History | US-12 | A customer's orders, newest first | [OrderQueries](../backend/src/QuickBite.Infrastructure/Persistence/Queries/OrderQueries.cs) |
| 7. Status | US-13, US-14 | Moving forward, cancelling, two people at once | [OrderStatusTests](../backend/tests/QuickBite.IntegrationTests/OrderStatusTests.cs) |
| 8. Release | | Sample data, request file, README, tag `v1.0` | [SampleData](../backend/src/QuickBite.Infrastructure/Persistence/SampleData.cs) |
| 9. Sprint 2 | US-15, US-16 | Vegetarian dishes, cancellation reason, tag `v2.0` | [UpgradeTests](../backend/tests/QuickBite.IntegrationTests/UpgradeTests.cs) |
| 10. Web app | | Screens for customers, kitchens and admins | [ui-design.md](specs/ui-design.md) |
| 11. One repository | | Backend, web app and docs together, more sample data | This folder |

The API and the web app started as two repositories, joined in step 11 with the history of both. At the
tags `v1.0` and `v2.0`, `docker-compose.yml` is still inside `backend`, and there is no `frontend`.

## Changing the database

Change the entity, then run this from the `backend` folder:

```
dotnet tool restore
dotnet ef migrations add NameOfChange -p src/QuickBite.Infrastructure -s src/QuickBite.Api -o Persistence/Migrations
```

Read the new file before using it. Never edit a migration that others have already run: add another one.

In Development the API applies new migrations when it starts. For a server, make a script with
`dotnet ef migrations script --idempotent -p src/QuickBite.Infrastructure -s src/QuickBite.Api` and run
that during the release.

## Changing the API

After changing a request or a response, start the API and run `npm run types` in `frontend`. It rewrites
`src/api/schema.d.ts`, and `npm run build` then shows every screen that no longer fits.
