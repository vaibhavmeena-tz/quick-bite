import { describe, expect, it } from 'vitest'
import type { Dish } from '../api/types'
import { estimate, setQuantity, type CartLine } from './cart'

const dish = (id: number, price: number): Dish => ({
  id, price, restaurantId: 1, name: `Dish ${id}`, description: null, category: 'Starter', isVegetarian: true, isAvailable: true,
})
const fee = { amount: 40, freeFrom: 500 }

describe('estimate', () => {
  it.each([
    [320, 40, 360],
    [499.99, 40, 539.99],
    [500, 0, 500],
  ])('charges delivery only below 500: %d', (price, deliveryFee, total) => {
    expect(estimate([{ dish: dish(1, price), quantity: 1 }], fee)).toEqual({ subtotal: price, deliveryFee, total })
  })

  it('does not lose paise to rounding', () => {
    // 3 x 33.33 + 1 x 0.2 is 100.18999999999998 with plain numbers
    const cart = [{ dish: dish(1, 33.33), quantity: 3 }, { dish: dish(2, 0.2), quantity: 1 }]
    expect(estimate(cart, fee).subtotal).toBe(100.19)
  })
})

describe('setQuantity', () => {
  it('keeps each dish on one line', () => {
    const cart = setQuantity(setQuantity([], dish(1, 10), 1), dish(1, 10), 3)
    expect(cart.map((line) => line.quantity)).toEqual([3])
  })

  it('removes a dish at 0 and stops at 10', () => {
    expect(setQuantity([{ dish: dish(1, 10), quantity: 1 }], dish(1, 10), 0)).toEqual([])
    expect(setQuantity([], dish(1, 10), 11)[0]?.quantity).toBe(10)
  })

  it('does not take a 21st dish', () => {
    let cart: CartLine[] = []
    for (let id = 1; id <= 21; id++) cart = setQuantity(cart, dish(id, 10), 1)
    expect(cart).toHaveLength(20)
  })
})
