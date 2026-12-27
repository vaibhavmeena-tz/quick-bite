import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, query } from './client'
import type { Customer, DeliveryFee, Dish, Order, OrderStatus, OrderSummary, Page, Restaurant, RestaurantDetails } from './types'

/** Order statuses change while people watch, so those screens ask again every few seconds. */
const LIVE = { refetchInterval: 5_000 }

/** Lists only: keep showing the old page until the new one is here. On a details page this would show the wrong order. */
const LIST = { placeholderData: keepPreviousData }

/** Reads a URL. The URL is also the cache key, so the same request is never kept twice. */
function useApi<T>(path: string, options: { enabled?: boolean; refetchInterval?: number; placeholderData?: typeof keepPreviousData } = {}) {
  return useQuery<T, ApiError>({
    queryKey: [path],
    queryFn: () => api<T>(path),
    ...options,
  })
}

export interface RestaurantFilters {
  city?: string
  openOnly?: boolean
  sortBy?: string
  sortDirection?: string
  page?: number
  pageSize?: number
}
export const useRestaurants = (filters: RestaurantFilters) =>
  useApi<Page<Restaurant>>(`/restaurants${query({ ...filters })}`, LIST)

export const useRestaurant = (id: number) => useApi<RestaurantDetails>(`/restaurants/${id}`)

export interface MenuFilters {
  category?: string
  vegetarianOnly?: boolean
  availableOnly?: boolean
  maxPrice?: number
  sortBy?: string
  sortDirection?: string
  page?: number
  pageSize?: number
}
export const useMenu = (restaurantId: number, filters: MenuFilters) =>
  useApi<Page<Dish>>(`/restaurants/${restaurantId}/dishes${query({ ...filters })}`, LIST)

export const useDeliveryFee = () => useApi<DeliveryFee>('/delivery-fee')

export const useCustomer = (id: number | null) => useApi<Customer>(`/customers/${id}`, { enabled: id !== null })

export interface OrderFilters {
  status?: OrderStatus
  page?: number
  pageSize?: number
}
export const useCustomerOrders = (customerId: number, filters: OrderFilters) =>
  useApi<Page<OrderSummary>>(`/customers/${customerId}/orders${query({ ...filters })}`, { ...LIVE, ...LIST })

export const useRestaurantOrders = (restaurantId: number, filters: OrderFilters) =>
  useApi<Page<OrderSummary>>(`/restaurants/${restaurantId}/orders${query({ ...filters })}`, { ...LIVE, ...LIST })

export const useOrder = (id: number, enabled = true) => useApi<Order>(`/orders/${id}`, { enabled, ...LIVE })

/**
 * Sends a change. Afterwards everything on screen is loaded again, whether it worked or not:
 * a refusal such as "the kitchen has already started" means our copy was out of date.
 */
export function useSend<TInput, TResult = void>(send: (input: TInput) => Promise<TResult>) {
  const client = useQueryClient()
  return useMutation<TResult, ApiError, TInput>({
    mutationFn: send,
    onSettled: () => client.invalidateQueries(),
  })
}
