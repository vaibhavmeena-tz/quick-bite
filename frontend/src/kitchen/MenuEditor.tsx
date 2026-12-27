import { useState, type FormEvent } from 'react'
import { api } from '../api/client'
import { useMenu, useSend } from '../api/hooks'
import { CATEGORIES, type Dish, type DishCategory, type SaveDish } from '../api/types'
import { Dialog, Empty, ErrorNote, Field, Loaded, Pager, Switch, VegMark } from '../components/ui'
import { useFilters } from '../components/useFilters'
import { formatMoney } from '../format'
import { useKitchenRestaurant } from './KitchenPage'

export function MenuEditor() {
  const { id: restaurantId } = useKitchenRestaurant()
  const filters = useFilters()
  const menu = useMenu(restaurantId, { page: filters.page, pageSize: 20 })
  const [editing, setEditing] = useState<Dish | 'new' | null>(null)
  const setAvailable = useSend(({ dish, isAvailable }: { dish: Dish; isAvailable: boolean }) =>
    api(`/restaurants/${restaurantId}/dishes/${dish.id}/availability`, 'PATCH', { isAvailable }))

  return (
    <>
      <div className="filters">
        <button className="button-main" onClick={() => setEditing('new')}>Add a dish</button>
        <p className="muted">Changes apply to new orders only. Orders already placed keep their price.</p>
      </div>
      <ErrorNote error={setAvailable.error} />
      <Loaded from={menu}>
        {(page) => page.items.length === 0 ? <Empty title="This menu is empty"><p>Add the first dish to start taking orders.</p></Empty> : (
          <>
            <ul className="dishes dishes-edit">
              {page.items.map((dish) => (
                <li key={dish.id} className={dish.isAvailable ? '' : 'is-off'}>
                  <VegMark vegetarian={dish.isVegetarian} />
                  <div>
                    <h2>{dish.name}</h2>
                    <p className="muted">{CATEGORIES[dish.category]}{dish.description && ` · ${dish.description}`}</p>
                  </div>
                  <span className="amount">{formatMoney(dish.price)}</span>
                  <Switch label={dish.isAvailable ? 'Available' : 'Unavailable'} checked={dish.isAvailable}
                    disabled={setAvailable.isPending} onChange={(isAvailable) => setAvailable.mutate({ dish, isAvailable })} />
                  <button className="button-quiet" aria-label={`Edit ${dish.name}`} onClick={() => setEditing(dish)}>Edit</button>
                </li>
              ))}
            </ul>
            <Pager page={page.page} totalPages={page.totalPages} onChange={(p) => filters.set('page', p)} />
          </>
        )}
      </Loaded>
      {editing && <DishDialog restaurantId={restaurantId} dish={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function DishDialog({ restaurantId, dish, onClose }: { restaurantId: number; dish: Dish | null; onClose: () => void }) {
  const save = useSend((body: SaveDish) => dish
    ? api(`/restaurants/${restaurantId}/dishes/${dish.id}`, 'PUT', body)
    : api(`/restaurants/${restaurantId}/dishes`, 'POST', body))

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    save.mutate({
      name: String(form.get('name')),
      description: String(form.get('description')) || null,
      price: Number(form.get('price')),
      category: form.get('category') as DishCategory,
      isVegetarian: form.get('isVegetarian') === 'on',
    }, { onSuccess: onClose })
  }

  const errors = save.error?.fields ?? {}
  return (
    <Dialog title={dish ? `Edit ${dish.name}` : 'Add a dish'} onClose={onClose}>
      <form onSubmit={submit}>
        <Field label="Name" error={errors.name}>
          <input name="name" required maxLength={100} defaultValue={dish?.name} autoFocus />
        </Field>
        <Field label="Description" hint="Optional" error={errors.description}>
          <textarea name="description" maxLength={500} rows={2} defaultValue={dish?.description ?? ''} />
        </Field>
        <div className="field-row">
          <Field label="Price in ₹" error={errors.price}>
            <input name="price" type="number" required min="0.01" max="10000" step="0.01" defaultValue={dish?.price} />
          </Field>
          <Field label="Category" error={errors.category}>
            <select name="category" required defaultValue={dish?.category ?? ''}>
              <option value="" disabled>Choose one</option>
              {Object.entries(CATEGORIES).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </select>
          </Field>
        </div>
        <label className="check"><input type="checkbox" name="isVegetarian" defaultChecked={dish?.isVegetarian} /> Vegetarian</label>
        {save.error && Object.keys(errors).length === 0 && <ErrorNote error={save.error} />}
        <div className="actions">
          <button type="button" className="button-quiet" onClick={onClose}>Cancel</button>
          <button className="button-main" disabled={save.isPending}>{dish ? 'Save changes' : 'Add dish'}</button>
        </div>
      </form>
    </Dialog>
  )
}
