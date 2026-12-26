import { expect, test, type APIRequestContext, type Page } from '@playwright/test'

/** Creates data through the API, so each test only clicks through the part it is about. */
async function setUp(request: APIRequestContext, { open = true, price = 160 } = {}) {
  const name = `Test Kitchen ${crypto.randomUUID().slice(0, 8)}`
  const restaurant = await (await request.post('/api/restaurants', { data: { name, city: 'Testville' } })).json()
  const dish = await (await request.post(`/api/restaurants/${restaurant.id}/dishes`, {
    data: { name: 'Tandoori Roti', price, category: 'MainCourse', isVegetarian: true },
  })).json()
  if (open) await request.patch(`/api/restaurants/${restaurant.id}/availability`, { data: { isOpen: true } })
  const customer = await (await request.post('/api/customers', {
    data: { fullName: 'Asha Rao', email: `${crypto.randomUUID()}@example.com`, phone: '9876543210' },
  })).json()
  return { restaurant, dish, customer }
}

const orderAs = (page: Page, customerId: number) =>
  page.addInitScript((id) => localStorage.setItem('quickbite.customerId', String(id)), customerId)

test('from a new restaurant to a delivered order', async ({ page }) => {
  const name = `Tandoor Tales ${crypto.randomUUID().slice(0, 8)}`

  await test.step('the admin adds a restaurant, which starts closed', async () => {
    await page.goto('/admin')
    await page.getByLabel('Name').fill(name)
    await page.getByLabel('City').fill('Pune')
    await page.getByRole('button', { name: 'Add restaurant' }).click()
    await expect(page.getByRole('status')).toContainText('starts closed')
    await page.getByRole('link', { name: 'Add its menu' }).click()
  })

  await test.step('the manager adds a dish and opens', async () => {
    await page.getByRole('button', { name: 'Add a dish' }).click()
    await page.getByLabel('Name').fill('Tandoori Roti')
    await page.getByLabel('Price').fill('160')
    await page.getByLabel('Category').selectOption('Main courses')
    await page.getByLabel('Vegetarian').check()
    await page.getByRole('button', { name: 'Add dish' }).click()
    await expect(page.getByRole('heading', { name: 'Tandoori Roti' })).toBeVisible()
    await page.getByRole('switch', { name: 'Closed' }).click()
    await expect(page.getByRole('switch', { name: 'Taking orders' })).toBeChecked()
  })
  const restaurantId = page.url().match(/kitchen\/(\d+)/)![1]

  await test.step('a new customer fills the bill, signs up, and the bill is still there', async () => {
    await page.goto(`/restaurants/${restaurantId}`)
    await page.getByRole('button', { name: 'Add Tandoori Roti' }).click()
    await page.getByRole('button', { name: 'One more' }).click()
    await expect(page.getByLabel('Bill')).toContainText('₹360.00') // 2 x 160 + 40 delivery
    await page.getByRole('button', { name: 'Place order' }).click()

    await page.getByLabel('Full name').fill('Neha Joshi')
    await page.getByLabel('Email').fill(`${crypto.randomUUID()}@example.com`)
    await page.getByLabel('Phone').fill('9123456780')
    await page.getByRole('button', { name: 'Sign up' }).click()
    await page.getByRole('button', { name: 'Place order' }).click()
    await expect(page.getByRole('heading', { name: 'Your order is placed' })).toBeVisible()
    await expect(page.getByLabel('Bill')).toContainText('₹360.00')
  })
  const orderUrl = page.url()

  await test.step('the kitchen moves it forward, one step at a time', async () => {
    await page.goto(`/kitchen/${restaurantId}`)
    for (const [column, action] of [['Placed', 'Start preparing'], ['Preparing', 'Send out'], ['Out for delivery', 'Mark delivered']]) {
      await page.getByRole('region', { name: column, exact: true }).getByRole('button', { name: action }).click()
    }
    await page.getByRole('link', { name: 'Finished' }).click()
    await expect(page.getByText('Delivered').last()).toBeVisible()
  })

  await test.step('the customer sees it delivered, and can no longer cancel', async () => {
    await page.goto(orderUrl)
    await expect(page.locator('[aria-current=step]')).toContainText('Delivered')
    await expect(page.getByRole('button', { name: 'Cancel this order' })).toHaveCount(0)
  })
})

test('cancelling asks for a reason and shows it on the order', async ({ page, request }) => {
  const { restaurant, dish, customer } = await setUp(request)
  await orderAs(page, customer.id)
  await page.goto(`/restaurants/${restaurant.id}`)
  await page.getByRole('button', { name: `Add ${dish.name}` }).click()
  await page.getByRole('button', { name: 'Place order' }).click()

  await page.getByRole('button', { name: 'Cancel this order' }).click()
  await page.getByLabel('Why are you cancelling?').fill('   ') // gets past the browser, not past the API
  await page.getByRole('button', { name: 'Cancel order' }).click()
  await expect(page.getByText('The Reason field is required.')).toBeVisible()

  await page.getByLabel('Why are you cancelling?').fill('Ordered by mistake')
  await page.getByRole('button', { name: 'Cancel order' }).click()
  await expect(page.getByText('Reason: Ordered by mistake')).toBeVisible()
})

test('the kitchen starts while the customer is still typing a reason', async ({ page, request }) => {
  const { restaurant, dish, customer } = await setUp(request)
  await orderAs(page, customer.id)
  const order = await (await request.post('/api/orders', {
    data: { customerId: customer.id, restaurantId: restaurant.id, items: [{ dishId: dish.id, quantity: 1 }] },
  })).json()
  await page.goto(`/orders/${order.id}`)
  await page.getByRole('button', { name: 'Cancel this order' }).click()
  await page.getByLabel('Why are you cancelling?').fill('Too slow')

  await request.patch(`/api/orders/${order.id}/status`, { data: { status: 'Preparing' } })
  await page.getByRole('button', { name: 'Cancel order' }).click()

  await expect(page.getByRole('alert')).toContainText('Only a Placed order can be cancelled')
})

test('a dish that sold out in the meantime is named, and the bill is kept', async ({ page, request }) => {
  const { restaurant, dish, customer } = await setUp(request)
  await orderAs(page, customer.id)
  await page.goto(`/restaurants/${restaurant.id}`)
  await page.getByRole('button', { name: `Add ${dish.name}` }).click()

  await request.patch(`/api/restaurants/${restaurant.id}/dishes/${dish.id}/availability`, { data: { isAvailable: false } })
  await page.getByRole('button', { name: 'Place order' }).click()

  await expect(page.getByRole('alert')).toContainText('Tandoori Roti')
  await expect(page.getByRole('alert')).toContainText('not available right now')
  await expect(page.getByLabel('Bill')).toContainText('Tandoori Roti')
})

test('a closed restaurant shows its menu but takes no orders', async ({ page, request }) => {
  const { restaurant, dish } = await setUp(request, { open: false })
  await page.goto(`/restaurants/${restaurant.id}`)

  await expect(page.getByText('is closed right now')).toBeVisible()
  await expect(page.getByRole('button', { name: `Add ${dish.name}` })).toBeDisabled()
})

test('an address that does not exist says so', async ({ page }) => {
  await page.goto('/orders/999999')
  await expect(page.getByRole('alert')).toContainText('Order 999999 was not found.')
})
