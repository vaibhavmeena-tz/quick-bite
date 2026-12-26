import { useEffect, useState } from 'react'
import type { DeliveryFee, Dish } from '../api/types'

export const MAX_QUANTITY = 10
export const MAX_DISHES = 20

export interface CartLine {
  dish: Dish
  quantity: number
}

/** Sets how many of a dish are wanted. 0 removes it. A dish is in the cart at most once. */
export function setQuantity(cart: CartLine[], dish: Dish, quantity: number): CartLine[] {
  const wanted = Math.min(quantity, MAX_QUANTITY)
  if (wanted <= 0) return cart.filter((line) => line.dish.id !== dish.id)
  if (cart.some((line) => line.dish.id === dish.id)) {
    return cart.map((line) => (line.dish.id === dish.id ? { dish, quantity: wanted } : line))
  }
  return cart.length >= MAX_DISHES ? cart : [...cart, { dish, quantity: wanted }]
}

/**
 * What the bill will probably be. The API works out the real one from its own prices.
 * Counted in whole paise, because 0.1 + 0.2 is not 0.3 in JavaScript.
 */
export function estimate(cart: CartLine[], fee: DeliveryFee) {
  const paise = cart.reduce((sum, line) => sum + Math.round(line.dish.price * 100) * line.quantity, 0)
  const subtotal = paise / 100
  const deliveryFee = subtotal >= fee.freeFrom ? 0 : fee.amount
  return { subtotal, deliveryFee, total: (paise + Math.round(deliveryFee * 100)) / 100 }
}

/** The cart for one restaurant. Survives a page reload, and ends with the browser tab. */
export function useCart(restaurantId: number) {
  const key = `quickbite.cart.${restaurantId}`
  const [cart, setCart] = useState<CartLine[]>(() => JSON.parse(sessionStorage.getItem(key) ?? '[]') as CartLine[])
  useEffect(() => sessionStorage.setItem(key, JSON.stringify(cart)), [key, cart])
  return [cart, setCart] as const
}
