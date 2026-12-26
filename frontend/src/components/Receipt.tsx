import type { ReactNode } from 'react'
import { formatMoney } from '../format'

interface ReceiptLine {
  key: number
  name: ReactNode
  quantity: number
  unitPrice: number
  lineTotal: number
}

/** A printed bill. The cart, the order page and the kitchen all show the same one. */
export function Receipt({ title, lines, subtotal, deliveryFee, total, children }: {
  title: ReactNode
  lines: ReceiptLine[]
  subtotal: number
  deliveryFee: number
  total: number
  children?: ReactNode
}) {
  return (
    <section className="receipt" aria-label="Bill">
      <header>{title}</header>
      <ul className="receipt-lines">
        {lines.map((line) => (
          <li key={line.key}>
            <span className="receipt-name">{line.name}</span>
            <span className="muted">{line.quantity} × {formatMoney(line.unitPrice)}</span>
            <span className="amount">{formatMoney(line.lineTotal)}</span>
          </li>
        ))}
      </ul>
      <dl>
        <div><dt>Subtotal</dt><dd>{formatMoney(subtotal)}</dd></div>
        <div><dt>Delivery</dt><dd>{deliveryFee === 0 ? 'Free' : formatMoney(deliveryFee)}</dd></div>
        <div className="receipt-total"><dt>Total</dt><dd>{formatMoney(total)}</dd></div>
      </dl>
      {children}
    </section>
  )
}
