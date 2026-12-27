import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { api } from '../api/client'
import { useOrder, useSend } from '../api/hooks'
import { STATUSES, type Order, type OrderStatus } from '../api/types'
import { OrderReceipt } from '../components/OrderReceipt'
import { Dialog, ErrorNote, Field, Loaded } from '../components/ui'
import { formatDateTime } from '../format'

const STEPS: OrderStatus[] = ['Placed', 'Preparing', 'OutForDelivery', 'Delivered']

export function OrderPage() {
  const order = useOrder(Number(useParams().id))
  const justPlaced = (useLocation().state as { justPlaced?: boolean } | null)?.justPlaced
  const [cancelling, setCancelling] = useState(false)

  return (
    <Loaded from={order}>
      {(o) => (
        <>
          <header className="page-head">
            <h1>{justPlaced && o.status === 'Placed' ? 'Your order is placed' : `Order ${o.id}`}</h1>
            <p className="muted">
              <Link to={`/restaurants/${o.restaurantId}`}>{o.restaurantName}</Link> · for {o.customerName} · {formatDateTime(o.placedAt)}
            </p>
          </header>
          <div className="order-layout">
            <section aria-label="Progress">
              {o.status === 'Cancelled' ? <Cancelled order={o} /> : <Progress order={o} />}
              {o.status === 'Placed' && (
                <button className="button-quiet button-danger" onClick={() => setCancelling(true)}>Cancel this order</button>
              )}
            </section>
            <OrderReceipt order={o} />
          </div>
          {cancelling && <CancelDialog order={o} onClose={() => setCancelling(false)} />}
        </>
      )}
    </Loaded>
  )
}

function Progress({ order }: { order: Order }) {
  const current = STEPS.indexOf(order.status)
  return (
    <ol className="progress">
      {STEPS.map((step, index) => (
        <li key={step} className={index <= current ? 'done' : ''} aria-current={index === current ? 'step' : undefined}>
          {STATUSES[step]}
          {index === current && <small className="muted">since {formatDateTime(order.statusChangedAt)}</small>}
        </li>
      ))}
    </ol>
  )
}

function Cancelled({ order }: { order: Order }) {
  return (
    <div className="note">
      <p><strong>This order was cancelled</strong>{order.cancelledAt && <> on {formatDateTime(order.cancelledAt)}</>}.</p>
      <p>{order.cancellationReason ? `Reason: ${order.cancellationReason}` : 'No reason was recorded.'}</p>
    </div>
  )
}

function CancelDialog({ order, onClose }: { order: Order; onClose: () => void }) {
  const [reason, setReason] = useState('')
  const cancel = useSend((body: { reason: string }) => api(`/orders/${order.id}/cancel`, 'POST', body))
  return (
    <Dialog title={`Cancel order ${order.id}?`} onClose={onClose}>
      <form onSubmit={(e) => { e.preventDefault(); cancel.mutate({ reason }, { onSuccess: onClose }) }}>
        <Field label="Why are you cancelling?" hint={`${reason.length} of 250 characters`} error={cancel.error?.fields.reason}>
          <textarea required maxLength={250} rows={3} autoFocus value={reason} onChange={(e) => setReason(e.target.value)} />
        </Field>
        {cancel.error && !cancel.error.fields.reason && <ErrorNote error={cancel.error} />}
        <div className="actions">
          <button type="button" className="button-quiet" onClick={onClose}>Keep the order</button>
          <button className="button-main button-danger-fill" disabled={cancel.isPending}>Cancel order</button>
        </div>
      </form>
    </Dialog>
  )
}
