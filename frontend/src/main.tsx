import '@fontsource-variable/bricolage-grotesque'
import '@fontsource-variable/figtree'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import { ApiError } from './api/client'
import { App } from './App'
import { CurrentCustomerProvider } from './customer/currentCustomer'
import './styles.css'

const client = new QueryClient({
  defaultOptions: {
    queries: {
      // Asking again does not turn a 404 into a 200. Only a server or network failure is worth one retry.
      retry: (failures, error) => failures < 1 && !(error instanceof ApiError && error.status >= 400 && error.status < 500),
    },
  },
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={client}>
      <CurrentCustomerProvider>
        <BrowserRouter><App /></BrowserRouter>
      </CurrentCustomerProvider>
    </QueryClientProvider>
  </StrictMode>,
)
