import { useState } from 'react'
import { Link } from 'react-router'
import { useRestaurants } from '../api/hooks'
import { Empty, Loaded, OpenTag, Pager } from '../components/ui'
import { useFilters } from '../components/useFilters'
import { plural } from '../format'

const SORTS = {
  'name-asc': 'Name, A to Z',
  'name-desc': 'Name, Z to A',
  'joinedAt-desc': 'Newest first',
  'joinedAt-asc': 'Oldest first',
}

export function RestaurantsPage() {
  const filters = useFilters()
  const [city, setCity] = useState(filters.get('city') ?? '')
  const sort = filters.get('sort') ?? 'name-asc'
  const [sortBy, sortDirection] = sort.split('-')
  const restaurants = useRestaurants({
    city: filters.get('city'), openOnly: filters.get('open') === 'true', sortBy, sortDirection, page: filters.page, pageSize: 12,
  })

  return (
    <>
      <h1>Where are you eating from?</h1>
      <form className="filters" onSubmit={(e) => { e.preventDefault(); filters.set('city', city.trim()) }}>
        <label className="search">
          <span className="visually-hidden">City</span>
          <input type="search" placeholder="City, for example Pune" value={city} onChange={(e) => setCity(e.target.value)} />
          <button>Search</button>
        </label>
        <label className="check">
          <input type="checkbox" checked={filters.get('open') === 'true'} onChange={(e) => filters.set('open', e.target.checked)} />
          Open now
        </label>
        <label className="inline">
          Sort by
          <select value={sort} onChange={(e) => filters.set('sort', e.target.value)}>
            {Object.entries(SORTS).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
      </form>

      <Loaded from={restaurants}>
        {(page) => page.items.length === 0 ? (
          <Empty title="No restaurants match">
            <p>Try another city, or include closed restaurants.</p>
          </Empty>
        ) : (
          <>
            <p className="muted">{plural(page.totalItems, 'restaurant')}</p>
            <ul className="places">
              {page.items.map((r) => (
                <li key={r.id} className={r.isOpen ? '' : 'is-off'}>
                  <Link to={`/restaurants/${r.id}`}>{r.name}</Link>
                  <span className="muted">{r.city}</span>
                  <OpenTag open={r.isOpen} />
                </li>
              ))}
            </ul>
            <Pager page={page.page} totalPages={page.totalPages} onChange={(p) => filters.set('page', p)} />
          </>
        )}
      </Loaded>
    </>
  )
}
