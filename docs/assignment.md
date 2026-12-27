# The assignment

The QuickBite capstone brief, rewritten as Markdown so that code and tests can point to a story. The
original document is the authority. Where a table and a story disagree, the story wins.

**In one line:** build the backend API for a platform where customers order food from local restaurants,
and restaurants fulfil those orders.

| Who | What they do |
|---|---|
| Platform admin | Adds restaurants |
| Restaurant manager | Manages the menu, opens and closes the restaurant, moves orders forward |
| Customer | Signs up, browses, orders, tracks and cancels |

## Rules that apply everywhere

- **An order is a financial record.** What a customer was charged never changes after the order is
  placed, even if the restaurant changes its prices or dish names.
- **Order history is permanent.** Removing a restaurant or customer never erases past orders.
- **Money** is in INR, accurate to 2 decimal places.
- **Paging.** Every list is returned one page at a time.
- **Out of scope:** login, online payment, delivery tracking, notifications, ratings and any user interface.

## Sprint 1, part A: restaurants and menus

| Story | As a | Acceptance criteria |
|---|---|---|
| **US-01** Onboard a restaurant | Platform admin | 1. Needs a name (at most 100 characters) and a city.<br>2. Starts closed; the time it joined is recorded.<br>3. The response has the restaurant, its identifier and where to fetch it. |
| **US-02** Browse restaurants | Customer | 1. Optional filters: city, only open ones.<br>2. Sort by name or date joined, both directions. Any other sort is rejected.<br>3. Paged, with the total number of restaurants and pages. |
| **US-03** View a restaurant | Customer | 1. Shows name, city, open or closed, and how many dishes are available now.<br>2. Unknown restaurant: not found. |
| **US-04** Open or close a restaurant | Restaurant manager | 1. Can be marked open or closed.<br>2. While closed it is still listed, but takes no new orders.<br>3. Orders already placed are not affected. |
| **US-05** Add a dish | Restaurant manager | 1. Name (at most 100), optional description (at most 500), price, and category: starter, main course, dessert or beverage.<br>2. Price more than ₹0 and at most ₹10,000.<br>3. Available by default.<br>4. Unknown restaurant: not found. |
| **US-06** Edit a dish | Restaurant manager | 1. Same rules as US-05.<br>2. Orders already placed do not change. |
| **US-07** Take a dish off sale | Restaurant manager | 1. Can be switched between available and unavailable.<br>2. Dishes are never deleted.<br>3. An unavailable dish cannot be ordered. |
| **US-08** Browse a menu | Customer | 1. Optional filters: category, maximum price, only available dishes.<br>2. Sort by price or name, both directions. Any other sort is rejected.<br>3. Paged, with totals.<br>4. Unknown restaurant: not found. |

## Sprint 1, part B: customers and orders

| Story | As a | Acceptance criteria |
|---|---|---|
| **US-09** Sign up | Customer | 1. Needs full name, a valid email and a 10-digit phone number.<br>2. One account per email, in any mix of upper and lower case. A repeat is a conflict.<br>3. The time they joined is recorded. |
| **US-10** Place an order | Customer | 1. One customer, one restaurant, and dishes with quantities.<br>2. 1 to 20 different dishes, each with a quantity of 1 to 10.<br>3. The same dish cannot appear twice.<br>4. Unknown customer or restaurant: not found.<br>5. Closed restaurant: rejected, and the customer is told why.<br>6. A dish that is unavailable or from another restaurant: rejected, naming the problem dishes.<br>7. Stores each dish's name and price at that moment, and the line total.<br>8. Delivery costs ₹40 below ₹500 and is free from ₹500. Both values are configurable.<br>9. Stores subtotal, delivery fee and total.<br>10. Starts as Placed; the time is recorded. |
| **US-11** View an order | Customer | 1. Shows status, restaurant, customer, time placed, every dish with quantity, price and line total, and the three amounts.<br>2. Unknown order: not found.<br>3. No separate database query per dish. |
| **US-12** See my order history | Customer | 1. Newest first, paged.<br>2. Optional filter: status.<br>3. Each row shows restaurant, number of dishes, total, status and time, not the dishes.<br>4. Unknown customer: not found. No orders: an empty list. |
| **US-13** Move an order forward | Restaurant manager | 1. Placed, Preparing, Out for delivery, Delivered, one step at a time.<br>2. Skipping or going back is a conflict.<br>3. Delivered and Cancelled are final.<br>4. The time of the last change is recorded. |
| **US-14** Cancel an order | Customer | 1. Only while Placed.<br>2. Later it is a conflict, and the response says why.<br>3. Unknown order: not found. |

## Sprint 2: changes after release

Sprint 1 counts as live. Its database and data are upgraded, never recreated.

| Story | As a | Acceptance criteria |
|---|---|---|
| **US-15** Vegetarian dishes | Customer | 1. Can be set when adding or editing a dish.<br>2. Every older dish counts as not vegetarian, and no data is lost.<br>3. The menu shows it and can be filtered by it. |
| **US-16** Reason for cancellation | Restaurant manager | 1. Cancelling needs a reason of at most 250 characters.<br>2. The reason and the time are stored.<br>3. Order details show both.<br>4. Orders cancelled earlier stay valid without them. |

## Delivery fee examples

| Dishes | Delivery | Total |
|---|---|---|
| ₹320.00 | ₹40.00 | ₹360.00 |
| ₹499.99 | ₹40.00 | ₹539.99 |
| ₹500.00 | ₹0.00 | ₹500.00 |

## Technical requirements

- One global `IExceptionHandler` turns domain exceptions into 404, 409 or 422, and everything else into
  500. Controllers have no try/catch.
- A generic `PagedResult<T>` and a generic `IQueryable<T>` paging extension method, used by every list.
- Structured logging with `ILogger<T>` templates for order placed, status changed and unexpected errors.
- Unit tests and integration tests.
- 400 for a request that is wrong in itself, 422 for a good request that a business rule blocks.

## What to hand in

- A Git repository with commits made along the way.
- A README that explains how to run the API and the tests from a fresh clone, with a short design note.
- A `.http` file or Postman collection with every story, including the failures.
- A 15-minute demo and code walkthrough.
- From a fresh clone, the project starts with Docker for PostgreSQL, applies its migrations and has
  sample restaurants, dishes and customers.
