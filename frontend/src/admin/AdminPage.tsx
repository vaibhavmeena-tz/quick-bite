import type { FormEvent } from 'react'
import { Link } from 'react-router'
import { api } from '../api/client'
import { useRestaurants, useSend } from '../api/hooks'
import type { Restaurant } from '../api/types'
import { Empty, ErrorNote, Field, Loaded, OpenTag, Pager } from '../components/ui'
import { useFilters } from '../components/useFilters'
import { formatDate } from '../format'

export function AdminPage() {
  const onboard = useSend((body: object) => api<Restaurant>('/restaurants', 'POST', body))
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const form = e.currentTarget
    onboard.mutate(Object.fromEntries(new FormData(form)), { onSuccess: () => form.reset() })
  }

  return (
    <>
      <h1>Restaurants on QuickBite</h1>
      <div className="admin-layout">
        <form className="panel" onSubmit={submit}>
          <h2>Add a restaurant</h2>
          <Field label="Name" error={onboard.error?.fields.name}><input name="name" required maxLength={100} /></Field>
          <Field label="City" error={onboard.error?.fields.city}><input name="city" required maxLength={100} /></Field>
          {onboard.error && Object.keys(onboard.error.fields).length === 0 && <ErrorNote error={onboard.error} />}
          <button className="button-main" disabled={onboard.isPending}>Add restaurant</button>
          {onboard.data && (
            <p className="note" role="status">
              {onboard.data.name} was added and starts closed. <Link to={`/kitchen/${onboard.data.id}/menu`}>Add its menu</Link>
            </p>
          )}
        </form>
        <RestaurantList linkTo={(r) => `/kitchen/${r.id}`} />
      </div>
    </>
  )
}

/** Also the first page of the kitchen area, where a manager picks their restaurant. */
export function RestaurantList({ linkTo }: { linkTo: (restaurant: Restaurant) => string }) {
  const filters = useFilters()
  const restaurants = useRestaurants({ sortBy: 'joinedAt', sortDirection: 'desc', page: filters.page, pageSize: 10 })
  return (
    <section aria-label="Restaurants">
      <Loaded from={restaurants}>
        {(page) => page.items.length === 0 ? <Empty title="No restaurants yet" /> : (
          <>
            <ul className="order-list">
              {page.items.map((r) => (
                <li key={r.id}>
                  <div>
                    <Link to={linkTo(r)}>{r.name}</Link>
                    <p className="muted">{r.city} · joined {formatDate(r.joinedAt)}</p>
                  </div>
                  <OpenTag open={r.isOpen} />
                </li>
              ))}
            </ul>
            <Pager page={page.page} totalPages={page.totalPages} onChange={(p) => filters.set('page', p)} />
          </>
        )}
      </Loaded>
    </section>
  )
}
