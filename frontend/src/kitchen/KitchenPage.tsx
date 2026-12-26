import { NavLink, Outlet, useOutletContext, useParams } from 'react-router'
import { api } from '../api/client'
import { useRestaurant, useSend } from '../api/hooks'
import type { RestaurantDetails } from '../api/types'
import { ErrorNote, Loaded, Switch } from '../components/ui'
import { plural } from '../format'

export const useKitchenRestaurant = () => useOutletContext<RestaurantDetails>()

export function KitchenPage() {
  const id = Number(useParams().id)
  const restaurant = useRestaurant(id)
  const setOpen = useSend((isOpen: boolean) => api(`/restaurants/${id}/availability`, 'PATCH', { isOpen }))

  return (
    <Loaded from={restaurant}>
      {(r) => (
        <>
          <header className="page-head page-head-row">
            <div>
              <h1>{r.name}</h1>
              <p className="muted">{r.city} · {plural(r.availableDishes, 'dish', 'dishes')} available</p>
            </div>
            <Switch label={r.isOpen ? 'Taking orders' : 'Closed'} checked={r.isOpen} disabled={setOpen.isPending} onChange={(on) => setOpen.mutate(on)} />
          </header>
          <ErrorNote error={setOpen.error} />
          <nav className="tabs tabs-page" aria-label="Kitchen">
            <NavLink end to={`/kitchen/${id}`}>Orders</NavLink>
            <NavLink to={`/kitchen/${id}/finished`}>Finished</NavLink>
            <NavLink to={`/kitchen/${id}/menu`}>Menu</NavLink>
          </nav>
          <Outlet context={r} />
        </>
      )}
    </Loaded>
  )
}
