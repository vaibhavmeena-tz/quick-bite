import { Link } from 'react-router'
import { useRestaurantOrders } from '../api/hooks'
import type { OrderStatus } from '../api/types'
import { Empty, Loaded, Pager, StatusTag } from '../components/ui'
import { useFilters } from '../components/useFilters'
import { formatDateTime, formatMoney, plural } from '../format'
import { useKitchenRestaurant } from './KitchenPage'

export function FinishedOrders() {
  const { id } = useKitchenRestaurant()
  const filters = useFilters()
  const status: OrderStatus = filters.get('status') === 'Cancelled' ? 'Cancelled' : 'Delivered'
  const orders = useRestaurantOrders(id, { status, page: filters.page, pageSize: 10 })

  return (
    <>
      <div className="filters">
        <label className="inline">
          Show
          <select value={status} onChange={(e) => filters.set('status', e.target.value)}>
            <option value="Delivered">Delivered</option>
            <option value="Cancelled">Cancelled</option>
          </select>
        </label>
      </div>
      <Loaded from={orders}>
        {(page) => page.items.length === 0 ? <Empty title={`No ${status.toLowerCase()} orders`} /> : (
          <>
            <ul className="order-list">
              {page.items.map((order) => (
                <li key={order.id}>
                  <div>
                    <Link to={`/orders/${order.id}`}>Order {order.id}</Link>
                    <p className="muted">{formatDateTime(order.placedAt)} · {plural(order.dishCount, 'dish', 'dishes')}</p>
                  </div>
                  <StatusTag status={order.status} />
                  <span className="amount">{formatMoney(order.total)}</span>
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
