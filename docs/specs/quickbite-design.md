# QuickBite design

How the system is built and why. The [assignment](../assignment.md) says what it must do and wins if the
two disagree.

## 1. Goals

- Every acceptance criterion works and has a test.
- It starts from a fresh clone with two commands.
- The rules about money and order status sit in one place, and no other code can get around them.

**Left out:** everything the assignment puts out of scope, and any library that would add more to learn
than it saves: MediatR, AutoMapper, a generic repository. The web app is an extra. It lives in its own
folder, and the API works without it.

## 2. The parts

```mermaid
flowchart LR
    Web["Web app<br>(React)"] -->|"/api"| Api
    Http["QuickBite.http"] --> Api
    subgraph Backend
        Api["Api<br>controllers, errors"] --> App["Application<br>use cases"]
        App --> Dom["Domain<br>rules"]
        App -. "interfaces" .-> Infra["Infrastructure<br>EF Core"]
    end
    Infra --> Db[("PostgreSQL")]
```

That is who calls whom when a request arrives. The project references are different: they only point
towards the rules, and a unit test fails if one points outwards.

```mermaid
flowchart RL
    Api --> Infrastructure --> Application --> Domain
```

| Project | Holds | Knows about |
|---|---|---|
| `QuickBite.Domain` | Entities, rules, repository interfaces | Nothing else |
| `QuickBite.Application` | One handler per change, requests, responses, query interfaces | Domain |
| `QuickBite.Infrastructure` | Table mapping, migrations, repositories, queries, sample data | Application, PostgreSQL |
| `QuickBite.Api` | Controllers, error handling, settings, startup | HTTP |

**A change** goes controller, handler, entity, repository, save. The entity decides whether it is allowed.
**A list or details page** goes controller, query, response. It reads only the columns it shows.

## 3. Data model

```mermaid
erDiagram
    RESTAURANT ||--o{ DISH : "has on its menu"
    RESTAURANT ||--o{ ORDER : receives
    CUSTOMER ||--o{ ORDER : places
    ORDER ||--|{ ORDER_LINE : contains
    DISH ||--o{ ORDER_LINE : "is copied into"
    RESTAURANT {
        int Id PK
        string Name "100"
        string City "100"
        bool IsOpen "starts false"
        datetime JoinedAt
    }
    DISH {
        int Id PK
        int RestaurantId FK
        string Name "100"
        string Description "500, optional"
        decimal Price
        string Category
        bool IsAvailable "starts true"
        bool IsVegetarian "Sprint 2"
    }
    CUSTOMER {
        int Id PK
        string FullName
        string Email UK "lower case"
        string Phone "10 digits"
        datetime JoinedAt
    }
    ORDER {
        int Id PK
        int CustomerId FK
        int RestaurantId FK
        string Status
        decimal Subtotal
        decimal DeliveryFee
        decimal Total
        datetime PlacedAt
        datetime StatusChangedAt
        string CancellationReason "Sprint 2, 250, optional"
        datetime CancelledAt "Sprint 2, optional"
    }
    ORDER_LINE {
        int Id PK
        int OrderId FK
        int DishId FK
        string DishName "copy"
        decimal UnitPrice "copy"
        int Quantity
        decimal LineTotal
    }
```

- **Money** is `numeric(12,2)` in PostgreSQL and `decimal` in C#, which are both exact.
- **Times** are UTC. The web app shows them in the reader's own time zone.
- **Status and category** are stored as words, so reordering the C# list cannot change old rows.
- **An order line copies** the dish name and price. It keeps the dish number too, but never reads the
  dish again.
- **Links from orders** to restaurants, customers and dishes use `Restrict`: the database refuses to
  delete anything an order points at.
- **Each order has a row version** (PostgreSQL's hidden `xmin` column). A change based on an old copy of
  the order is refused.

## 4. Endpoints

| Story | Request | Success |
|---|---|---|
| US-01 | `POST /api/restaurants` | 201, `Location` |
| US-02 | `GET /api/restaurants` with `city`, `openOnly`, `sortBy` = `name` or `joinedAt` | 200, paged |
| US-03 | `GET /api/restaurants/{id}` | 200 |
| US-04 | `PATCH /api/restaurants/{id}/availability` with `{ "isOpen": true }` | 204 |
| US-05 | `POST /api/restaurants/{id}/dishes` | 201 |
| US-06 | `PUT /api/restaurants/{id}/dishes/{dishId}` | 200 |
| US-07 | `PATCH /api/restaurants/{id}/dishes/{dishId}/availability` with `{ "isAvailable": false }` | 204 |
| US-08, US-15 | `GET /api/restaurants/{id}/dishes` with `category`, `maxPrice`, `availableOnly`, `vegetarianOnly`, `sortBy` = `name` or `price` | 200, paged |
| US-09 | `POST /api/customers` | 201, `Location` |
| US-10 | `POST /api/orders` | 201, `Location` |
| US-11, US-16 | `GET /api/orders/{id}` | 200 |
| US-12 | `GET /api/customers/{id}/orders` with `status` | 200, paged |
| US-13 | `PATCH /api/orders/{id}/status` with `{ "status": "Preparing" }` | 204 |
| US-14, US-16 | `POST /api/orders/{id}/cancel` with `{ "reason": "..." }` | 204 |

Three more only read, and belong to no story: `GET /api/customers/{id}` is where a sign-up's `Location`
points. `GET /api/restaurants/{id}/orders` and `GET /api/delivery-fee` serve the web app.

**Every list** takes `page` (from 1) and `pageSize` (1 to 100, normally 20), and answers with `items`,
`page`, `pageSize`, `totalItems` and `totalPages`. Sorting takes `sortDirection` = `asc` or `desc`. Every
sort ends with the ID, so a row never jumps between pages.

## 5. Placing an order

```mermaid
flowchart TD
    Start(["POST /api/orders"]) --> Shape{"Is the request valid?<br>1 to 20 dishes, no repeats,<br>quantities 1 to 10"}
    Shape -->|no| R400["400"]
    Shape -->|yes| Found{"Do the customer and<br>the restaurant exist?"}
    Found -->|no| R404["404"]
    Found -->|yes| Open{"Is the restaurant open?"}
    Open -->|no| Closed["422, closed"]
    Open -->|yes| Dishes{"Can every dish<br>be ordered here?"}
    Dishes -->|no| Problems["422, lists every<br>problem dish"]
    Dishes -->|yes| Price["Copy names and prices,<br>add up the subtotal"]
    Price --> Fee{"Subtotal at least 500?"}
    Fee -->|yes| Free["Delivery 0"]
    Fee -->|no| Paid["Delivery 40"]
    Free --> Save["Save everything<br>in one transaction"]
    Paid --> Save
    Save --> Done(["201"])
```

The 400 check needs no database. Everything below "is the restaurant open" happens inside `Order.Place`,
which either returns a complete order or throws. The request has no price field: the customer says what
they want, and the API says what it costs.

```mermaid
sequenceDiagram
    actor Customer
    participant C as OrdersController
    participant H as PlaceOrderHandler
    participant O as Order (Domain)
    participant D as PostgreSQL
    Customer->>C: POST /api/orders
    C->>H: checked request
    H->>D: load customer, restaurant, dishes
    D-->>H: what they are right now
    H->>O: Order.Place(...)
    O-->>H: order with copied prices and totals
    H->>D: save order and lines together
    H-->>C: order number
    C->>D: read the order in one query
    C-->>Customer: 201 with the full order
```

## 6. Order status

```mermaid
stateDiagram-v2
    [*] --> Placed: customer orders
    Placed --> Preparing: restaurant
    Preparing --> OutForDelivery: restaurant
    OutForDelivery --> Delivered: restaurant
    Placed --> Cancelled: customer, with a reason
    Delivered --> [*]
    Cancelled --> [*]
```

Every other change is a 409 that names the current status. If the customer cancels at the same moment the
kitchen starts, both may pass the check, but the row version lets only one of them save. The other gets a
409.

## 7. Errors

```mermaid
flowchart LR
    Request --> Valid{"Valid by itself?"}
    Valid -->|no| E400["400"]
    Valid -->|yes| Work["Handler and rules"]
    Work -->|fine| Ok["200, 201, 204"]
    Work -->|throws| Handler["GlobalExceptionHandler"]
    Handler -->|NotFoundException| E404["404"]
    Handler -->|ConflictException| E409["409"]
    Handler -->|BusinessRuleException| E422["422"]
    Handler -->|anything else| E500["500, logged"]
```

Controllers have no try/catch. A 500 tells the caller nothing except a `traceId`, which finds the full
error in the log. Logs hold order and customer numbers, never an email or a phone number.

## 8. Choices the assignment left open

| Question | Choice | Why |
|---|---|---|
| Unknown dish in an order | 422, listed with the other problem dishes | It takes a lookup to know, and the customer can fix everything at once |
| Price with more than 2 decimals | 400 | Rounding it quietly would charge something nobody typed |
| "Cancelled" sent to the status endpoint | 400, pointing to the cancel endpoint | Cancelling needs a reason |
| `isVegetarian` left out | Not vegetarian, also when editing | The safe mistake for someone who eats no meat |
| "Number of dishes" in the history | Different dishes, not portions | It matches "1 to 20 different dishes" |
| Longest city name | 100 characters | The same as a restaurant's name |

## 9. Sprint 2

Sprint 1 counts as live, so its migrations are never edited. Two new ones only add columns:

- `IsVegetarian`, required, with `false` for every dish that already exists.
- `CancellationReason` and `CancelledAt`, both optional, so older cancelled orders stay valid.

`UpgradeTests` creates the Sprint 1 database, fills it, runs the two migrations and compares every row.

## 10. Tests

| Kind | How | What it proves |
|---|---|---|
| Unit | Plain C#, no database | Fees at 320, 499.99 and 500, every status change, limits, project references |
| Integration | The real API on a real PostgreSQL in a throwaway container | Each status code, two requests at once, one query per order page, the upgrade |
| Web app, unit | Vitest | The bill's arithmetic, error handling |
| Web app, browser | Playwright, against the real API | A whole order from restaurant to delivery, cancelling, a dish that sells out |

A real PostgreSQL is used because an in-memory stand-in has no unique index, row version or foreign keys,
and those are exactly what some rules depend on.
