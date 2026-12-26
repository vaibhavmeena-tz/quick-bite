import { Link, Navigate } from 'react-router'
import { useCustomer, useCustomerOrders } from '../api/hooks'
import { STATUSES, type OrderStatus } from '../api/types'
import { Empty, Loaded, Pager, StatusTag } from '../components/ui'
import { useFilters } from '../components/useFilters'
import { formatDateTime, formatMoney, plural } from '../format'
import { useCurrentCustomer } from './currentCustomer'

export function OrdersPage() {
  const { customerId } = useCurrentCustomer()
  return customerId === null ? <Navigate to="/who" state={{ next: '/orders' }} replace /> : <Orders key={customerId} customerId={customerId} />
}

function Orders({ customerId }: { customerId: number }) {
  const filters = useFilters()
  const customer = useCustomer(customerId)
  const status = filters.get('status') as OrderStatus | undefined
  const orders = useCustomerOrders(customerId, { status, page: filters.page, pageSize: 10 })

  return (
    <>
      <header className="page-head">
        <h1>Your orders</h1>
        {customer.data && <p className="muted">{customer.data.fullName}, customer {customer.data.id}</p>}
      </header>
      <div className="filters">
        <label className="inline">
          Status
          <select value={status ?? ''} onChange={(e) => filters.set('status', e.target.value)}>
            <option value="">All</option>
            {Object.entries(STATUSES).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
      </div>
      <Loaded from={orders}>
        {(page) => page.items.length === 0 ? (
          <Empty title={status ? `No orders are ${STATUSES[status].toLowerCase()}` : 'No orders yet'}>
            <Link to="/">Find a restaurant</Link>
          </Empty>
        ) : (
          <>
            <ul className="order-list">
              {page.items.map((order) => (
                <li key={order.id}>
                  <div>
                    <Link to={`/orders/${order.id}`}>{order.restaurantName}</Link>
                    <p className="muted">Order {order.id} · {formatDateTime(order.placedAt)} · {plural(order.dishCount, 'dish', 'dishes')}</p>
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
