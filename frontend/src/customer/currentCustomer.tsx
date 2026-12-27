import { createContext, use, useState, type ReactNode } from 'react'

const KEY = 'quickbite.customerId'
const Context = createContext<{ customerId: number | null; setCustomerId: (id: number | null) => void } | null>(null)

/** The API has no login, so the browser just remembers which customer is using it. This is not security. */
export function CurrentCustomerProvider({ children }: { children: ReactNode }) {
  const [customerId, set] = useState<number | null>(() => Number(localStorage.getItem(KEY)) || null)
  const setCustomerId = (id: number | null) => {
    if (id === null) localStorage.removeItem(KEY)
    else localStorage.setItem(KEY, String(id))
    set(id)
  }
  return <Context value={{ customerId, setCustomerId }}>{children}</Context>
}

export function useCurrentCustomer() {
  const context = use(Context)
  if (!context) throw new Error('useCurrentCustomer needs a CurrentCustomerProvider above it.')
  return context
}
