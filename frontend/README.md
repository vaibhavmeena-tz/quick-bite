# QuickBite web

The browser side of [QuickBite](../QuickBite): customers order, kitchens move orders forward, and an
admin adds restaurants. The backend is a separate repository and works without this one.

React 19, TypeScript, Vite, TanStack Query, React Router.

## Run it

You need Node.js 22.12 or later, and the QuickBite API running on port 5080 (see its README).

```
npm install
npm run dev
```

Open http://localhost:5173. There is no login: under **Who is ordering?**, sign up or continue as
customer 1, 2 or 3 from the sample data.

## Test it

| Command | What it checks | Needs |
|---|---|---|
| `npm test` | The bill's arithmetic and the error handling | Nothing |
| `npm run e2e` | Clicks through the real app in a browser, against the real API | The API running, and Microsoft Edge |
| `npm run build` | Types, then a production build | Nothing |

The browser tests create their own restaurants and customers in your local database. To clear them,
run `docker compose down -v` in the backend folder and start it again.

## How it is put together

| Folder | What is in it |
|---|---|
| `src/api` | The only code that talks to the backend: one `api()` function, one hook per request |
| `src/customer`, `src/kitchen`, `src/admin` | One folder per kind of user |
| `src/components` | Pieces they share, such as the printed bill |
| `e2e` | Browser tests |

- **Types come from the API.** `npm run types` rewrites `src/api/schema.d.ts` from the running
  backend. If a field is renamed there, `npm run build` fails here.
- **The API makes the decisions.** The bill shown before ordering is an estimate; the order page only
  shows numbers the API stored. The kitchen's buttons name the next step, and the API can still refuse.
- **No CORS.** The browser only talks to Vite, which passes `/api` on to port 5080. To host the app
  for real, the web server in front must do the same.
- **Not secure, on purpose.** Login is outside the assignment, so anyone can open the kitchen and
  admin pages.
