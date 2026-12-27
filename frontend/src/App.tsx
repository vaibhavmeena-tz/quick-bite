import { Link, NavLink, Outlet, Route, Routes } from 'react-router'
import { AdminPage, RestaurantList } from './admin/AdminPage'
import { useCustomer } from './api/hooks'
import { Empty } from './components/ui'
import { useCurrentCustomer } from './customer/currentCustomer'
import { MenuPage } from './customer/MenuPage'
import { OrderPage } from './customer/OrderPage'
import { OrdersPage } from './customer/OrdersPage'
import { RestaurantsPage } from './customer/RestaurantsPage'
import { WhoPage } from './customer/WhoPage'
import { FinishedOrders } from './kitchen/FinishedOrders'
import { KitchenPage } from './kitchen/KitchenPage'
import { MenuEditor } from './kitchen/MenuEditor'
import { OrderBoard } from './kitchen/OrderBoard'

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<RestaurantsPage />} />
        <Route path="restaurants/:id" element={<MenuPage />} />
        <Route path="orders" element={<OrdersPage />} />
        <Route path="orders/:id" element={<OrderPage />} />
        <Route path="who" element={<WhoPage />} />
        <Route path="kitchen" element={<><h1>Which kitchen is yours?</h1><RestaurantList linkTo={(r) => `/kitchen/${r.id}`} /></>} />
        <Route path="kitchen/:id" element={<KitchenPage />}>
          <Route index element={<OrderBoard />} />
          <Route path="finished" element={<FinishedOrders />} />
          <Route path="menu" element={<MenuEditor />} />
        </Route>
        <Route path="admin" element={<AdminPage />} />
        <Route path="*" element={<Empty title="There is no page here"><Link to="/">Go to restaurants</Link></Empty>} />
      </Route>
    </Routes>
  )
}

function Layout() {
  const { customerId } = useCurrentCustomer()
  const customer = useCustomer(customerId)
  return (
    <>
      <header className="top">
        <Link to="/" className="brand">QuickBite</Link>
        <nav aria-label="Main">
          <NavLink to="/" end>Restaurants</NavLink>
          <NavLink to="/orders">Orders</NavLink>
          <NavLink to="/kitchen" className="nav-staff">Kitchen</NavLink>
          <NavLink to="/admin">Admin</NavLink>
        </nav>
        <Link to="/who" className="who">{customerId !== null && customer.data ? customer.data.fullName : 'Who is ordering?'}</Link>
      </header>
      <main><Outlet /></main>
    </>
  )
}
