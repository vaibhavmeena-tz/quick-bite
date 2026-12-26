import { useNavigate, useParams } from 'react-router'
import { api } from '../api/client'
import { useDeliveryFee, useMenu, useRestaurant, useSend } from '../api/hooks'
import { CATEGORIES, type Dish, type Order, type PlaceOrder } from '../api/types'
import { Receipt } from '../components/Receipt'
import { Empty, ErrorNote, Loaded, OpenTag, Pager, VegMark } from '../components/ui'
import { useFilters } from '../components/useFilters'
import { formatMoney, plural } from '../format'
import { estimate, MAX_DISHES, MAX_QUANTITY, setQuantity, useCart } from './cart'
import { useCurrentCustomer } from './currentCustomer'

const SORTS = {
  'name-asc': 'Name, A to Z',
  'price-asc': 'Price, low to high',
  'price-desc': 'Price, high to low',
}

export function MenuPage() {
  const { id } = useParams()
  return <Menu key={id} restaurantId={Number(id)} /> // key: another restaurant means another cart
}

function Menu({ restaurantId }: { restaurantId: number }) {
  const filters = useFilters()
  const navigate = useNavigate()
  const { customerId } = useCurrentCustomer()
  const [sortBy, sortDirection] = (filters.get('sort') ?? 'name-asc').split('-')

  const restaurant = useRestaurant(restaurantId)
  const fee = useDeliveryFee()
  const menu = useMenu(restaurantId, {
    category: filters.get('category'), vegetarianOnly: filters.get('veg') === 'true',
    sortBy, sortDirection, page: filters.page, pageSize: 50,
  })

  const [savedCart, setCart] = useCart(restaurantId)
  // Prices may have changed since a dish went into the cart, so prefer what the menu says now.
  const cart = savedCart.map((line) => ({ ...line, dish: menu.data?.items.find((d) => d.id === line.dish.id) ?? line.dish }))
  const change = (dish: Dish, quantity: number) => setCart((previous) => setQuantity(previous, dish, quantity))

  const placeOrder = useSend((order: PlaceOrder) => api<Order>('/orders', 'POST', order))
  const place = () => {
    if (customerId === null) {
      navigate('/who', { state: { next: `/restaurants/${restaurantId}` } })
      return
    }
    const items = cart.map((line) => ({ dishId: line.dish.id, quantity: line.quantity }))
    placeOrder.mutate({ customerId, restaurantId, items }, {
      onSuccess: (order) => { setCart([]); navigate(`/orders/${order.id}`, { state: { justPlaced: true } }) },
    })
  }

  return (
    <Loaded from={restaurant}>
      {(r) => (
        <>
          <header className="page-head">
            <h1>{r.name}</h1>
            <p><OpenTag open={r.isOpen} /> {r.city} · {plural(r.availableDishes, 'dish', 'dishes')} available</p>
          </header>
          {!r.isOpen && <p className="note">{r.name} is closed right now. You can read the menu, but not order.</p>}

          <div className="menu-layout">
            <section aria-label="Menu">
              <div className="filters">
                <div className="tabs" role="group" aria-label="Category">
                  {[['', 'All'], ...Object.entries(CATEGORIES)].map(([value, label]) => (
                    <button key={value} aria-pressed={(filters.get('category') ?? '') === value} onClick={() => filters.set('category', value)}>
                      {label}
                    </button>
                  ))}
                </div>
                <label className="check">
                  <input type="checkbox" checked={filters.get('veg') === 'true'} onChange={(e) => filters.set('veg', e.target.checked)} />
                  Vegetarian only
                </label>
                <label className="inline">
                  Sort by
                  <select value={filters.get('sort') ?? 'name-asc'} onChange={(e) => filters.set('sort', e.target.value)}>
                    {Object.entries(SORTS).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
                  </select>
                </label>
              </div>

              <Loaded from={menu}>
                {(page) => page.items.length === 0 ? <Empty title="No dishes match these filters" /> : (
                  <>
                    <ul className="dishes">
                      {page.items.map((dish) => (
                        <li key={dish.id} className={dish.isAvailable ? '' : 'is-off'}>
                          <VegMark vegetarian={dish.isVegetarian} />
                          <div>
                            <h2>{dish.name}</h2>
                            {dish.description && <p className="muted">{dish.description}</p>}
                          </div>
                          <span className="amount">{formatMoney(dish.price)}</span>
                          {dish.isAvailable
                            ? <Stepper dish={dish} disabled={!r.isOpen} full={cart.length >= MAX_DISHES} onChange={change}
                                quantity={cart.find((line) => line.dish.id === dish.id)?.quantity ?? 0} />
                            : <span className="muted sold-out">Not available</span>}
                        </li>
                      ))}
                    </ul>
                    <Pager page={page.page} totalPages={page.totalPages} onChange={(p) => filters.set('page', p)} />
                  </>
                )}
              </Loaded>
            </section>

            <aside id="bill">
              {cart.length === 0 || !fee.data ? (
                <div className="receipt receipt-empty">
                  <header>Your bill</header>
                  <p className="muted">Add a dish and it appears here.</p>
                  {fee.data && <p className="muted">Delivery is {formatMoney(fee.data.amount)}, and free from {formatMoney(fee.data.freeFrom)}.</p>}
                </div>
              ) : (
                <Receipt title="Your bill" {...estimate(cart, fee.data)}
                  lines={cart.map(({ dish, quantity }) => ({
                    key: dish.id, name: dish.name, quantity, unitPrice: dish.price, lineTotal: Math.round(dish.price * 100) * quantity / 100,
                  }))}>
                  <ErrorNote error={placeOrder.error} />
                  <button className="button-main" disabled={!r.isOpen || placeOrder.isPending} onClick={place}>
                    {placeOrder.isPending ? 'Placing order…' : 'Place order'}
                  </button>
                  <button className="button-quiet" onClick={() => { setCart([]); placeOrder.reset() }}>Clear the bill</button>
                </Receipt>
              )}
            </aside>
          </div>
          {cart.length > 0 && fee.data && (
            <a className="bill-bar" href="#bill">
              <span>{plural(cart.length, 'dish', 'dishes')}</span>
              <span>See the bill, {formatMoney(estimate(cart, fee.data).total)}</span>
            </a>
          )}
        </>
      )}
    </Loaded>
  )
}

function Stepper({ dish, quantity, disabled, full, onChange }: {
  dish: Dish
  quantity: number
  disabled: boolean
  full: boolean
  onChange: (dish: Dish, quantity: number) => void
}) {
  if (quantity === 0) {
    return (
      <button className="button-add" disabled={disabled || full} aria-label={`Add ${dish.name}`}
        title={full ? `An order has at most ${MAX_DISHES} different dishes` : undefined} onClick={() => onChange(dish, 1)}>
        Add
      </button>
    )
  }
  return (
    <div className="stepper" role="group" aria-label={`Quantity of ${dish.name}`}>
      <button aria-label="One less" onClick={() => onChange(dish, quantity - 1)}>−</button>
      <output>{quantity}</output>
      <button aria-label="One more" disabled={quantity >= MAX_QUANTITY} onClick={() => onChange(dish, quantity + 1)}>+</button>
    </div>
  )
}
