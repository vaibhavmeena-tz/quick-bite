import type { components } from './schema'

// Generated from the API itself with "npm run types". If the backend renames a field, the build fails here.
type Schemas = components['schemas']

export type Restaurant = Schemas['RestaurantResponse']
export type RestaurantDetails = Schemas['RestaurantDetailsResponse']
export type Dish = Schemas['DishResponse']
export type DishCategory = Schemas['DishCategory']
export type SaveDish = Schemas['SaveDishRequest']
export type Customer = Schemas['CustomerResponse']
export type Order = Schemas['OrderResponse']
export type OrderSummary = Schemas['OrderSummaryResponse']
export type OrderStatus = Schemas['OrderStatus']
export type PlaceOrder = Schemas['PlaceOrderRequest']
export type DeliveryFee = Schemas['DeliveryFeePolicy']

export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages?: number
}

export const CATEGORIES: Record<DishCategory, string> = {
  Starter: 'Starters',
  MainCourse: 'Main courses',
  Dessert: 'Desserts',
  Beverage: 'Beverages',
}

export const STATUSES: Record<OrderStatus, string> = {
  Placed: 'Placed',
  Preparing: 'Preparing',
  OutForDelivery: 'Out for delivery',
  Delivered: 'Delivered',
  Cancelled: 'Cancelled',
}
