# Web app design

The web app has three areas for three kinds of user. There is no login, so anyone can open each of them.

```mermaid
flowchart TD
    Top["Top bar"] --> R["Restaurants"]
    Top --> O["Orders"]
    Top --> K["Kitchen: choose yours"]
    Top --> A["Admin: add a restaurant"]
    Top --> W["Who is ordering?"]
    R --> M["Menu and bill"]
    M -->|place order| D["Order details, cancel"]
    M -->|nobody chosen yet| W
    W -->|back to the menu| M
    O --> D
    K --> B["Order board"]
    K --> F["Finished orders"]
    K --> E["Menu editor"]
```

| Area | Folder | Stories |
|---|---|---|
| Customer | [customer](../../frontend/src/customer) | US-02, 03, 08 to 12, 14 to 16 |
| Kitchen | [kitchen](../../frontend/src/kitchen) | US-04 to 07, 13, 15 |
| Admin | [admin](../../frontend/src/admin) | US-01 |

## The idea

An order is a bill, so it looks like one: a printed receipt with a torn edge. The same receipt appears
while choosing dishes, on the order page and in the kitchen. Everything around it stays plain.

## Colours

They are CSS variables at the top of [styles.css](../../frontend/src/styles.css).

| Name | Value | Used for |
|---|---|---|
| Brinjal | `#4A1D5F` | Top bar, main buttons, links |
| Marigold | `#F2A516` | Current page, focus outline |
| Ground | `#F4F4F8` | Page background |
| Surface | `#FFFFFF` | Lists, forms, the bill |
| Ink | `#241A2E` | Text |
| Muted | `#675D72` | Less important text |
| Veg | `#0B7A34` | Vegetarian mark, switches that are on |
| Non-veg | `#9A3520` | Non-vegetarian mark |
| Danger | `#AB2424` | Errors, cancelling |

Vegetarian and non-vegetarian dishes use the square mark known from Indian food packets, with a
different shape inside each, so colour is never the only difference.

## Type

Bricolage Grotesque for headings, Figtree for everything else. The app serves both itself. Amounts use
digits of equal width, so they line up in a column.

## How it behaves

- **The API decides.** The bill beside the menu is an estimate. The order page shows only what the API
  stored.
- **Errors are shown in the API's words**, next to the button that caused them. If dishes sold out, they
  are named and the bill is kept.
- **Order pages and the order board refresh** every 5 seconds.
- **The cart** is kept per restaurant until the browser tab closes. The chosen customer is remembered
  longer.
- **Small screens** put the bill under the menu, with a bar at the bottom that leads to it.
- **Keyboard and motion:** focus is always visible, and movement is off for people who ask for less.

## Talking to the API

- [client.ts](../../frontend/src/api/client.ts) is the only code that sends requests, with one hook per
  request in [hooks.ts](../../frontend/src/api/hooks.ts).
- `schema.d.ts` is generated from the API by `npm run types`. If a field is renamed there,
  `npm run build` fails here.
- The browser only talks to Vite, which passes `/api` on to port 5080, so the API needs no CORS settings.
  To host the app for real, the web server in front must do the same.
