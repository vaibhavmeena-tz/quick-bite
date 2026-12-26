import { useState } from 'react'
import { api } from '../api/client'
import { useOrder, useRestaurantOrders, useSend } from '../api/hooks'
import { STATUSES, type OrderStatus, type OrderSummary } from '../api/types'
import { OrderReceipt } from '../components/OrderReceipt'
import { ErrorNote, Loaded } from '../components/ui'
import { formatDateTime, formatMoney, plural } from '../format'
import { useKitchenRestaurant } from './KitchenPage'

/** What the button on each ticket does. The API enforces the order of steps; this only names them. */
const NEXT = {
  Placed: { status: 'Preparing', action: 'Start preparing' },
  Preparing: { status: 'OutForDelivery', action: 'Send out' },
  OutForDelivery: { status: 'Delivered', action: 'Mark delivered' },
} satisfies Partial<Record<OrderStatus, { status: OrderStatus; action: string }>>

type ActiveStatus = keyof typeof NEXT

export function OrderBoard() {
  const { id } = useKitchenRestaurant()
  return (
    <div className="board">
      {(Object.keys(NEXT) as ActiveStatus[]).map((status) => <Column key={status} restaurantId={id} status={status} />)}
    </div>
  )
}

function Column({ restaurantId, status }: { restaurantId: number; status: ActiveStatus }) {
  const orders = useRestaurantOrders(restaurantId, { status, pageSize: 50 })
  return (
    <section className={`column column-${status.toLowerCase()}`} aria-label={STATUSES[status]}>
      <h2>{STATUSES[status]} {orders.data && <span className="count">{orders.data.totalItems}</span>}</h2>
      <Loaded from={orders}>
        {(page) => (
          <>
            {page.items.length === 0 && <p className="muted">Nothing here.</p>}
            {page.items.map((order) => <Ticket key={order.id} order={order} status={status} />)}
            {page.totalItems > page.items.length && <p className="muted">Showing the newest {page.items.length}.</p>}
          </>
        )}
      </Loaded>
    </section>
  )
}

function Ticket({ order, status }: { order: OrderSummary; status: ActiveStatus }) {
  const [open, setOpen] = useState(false)
  const details = useOrder(order.id, open) // only loaded when somebody asks
  const next = NEXT[status]
  const move = useSend((to: OrderStatus) => api(`/orders/${order.id}/status`, 'PATCH', { status: to }))
  return (
    <article className="ticket">
      <header>
        <h3>Order {order.id}</h3>
        <span className="amount">{formatMoney(order.total)}</span>
      </header>
      <p className="muted">{formatDateTime(order.placedAt)} · {plural(order.dishCount, 'dish', 'dishes')}</p>
      {open && <Loaded from={details}>{(o) => <OrderReceipt order={o} />}</Loaded>}
      <ErrorNote error={move.error} />
      <div className="actions">
        <button className="button-quiet" aria-expanded={open} onClick={() => setOpen(!open)}>{open ? 'Hide dishes' : 'Show dishes'}</button>
        <button className="button-main" disabled={move.isPending} onClick={() => move.mutate(next.status)}>{next.action}</button>
      </div>
    </article>
  )
}
