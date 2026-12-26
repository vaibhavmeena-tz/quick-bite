import type { Order } from '../api/types'
import { Receipt } from './Receipt'

/** The bill as it was stored. Nothing here is calculated: the API's numbers are the record. */
export const OrderReceipt = ({ order }: { order: Order }) => (
  <Receipt title={`Order ${order.id}`} subtotal={order.subtotal} deliveryFee={order.deliveryFee} total={order.total}
    lines={order.lines.map((line) => ({
      key: line.dishId, name: line.dishName, quantity: line.quantity, unitPrice: line.unitPrice, lineTotal: line.lineTotal,
    }))} />
)
