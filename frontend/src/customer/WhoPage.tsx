import { useState, type FormEvent } from 'react'
import { useLocation, useNavigate } from 'react-router'
import { api } from '../api/client'
import { useSend } from '../api/hooks'
import type { Customer } from '../api/types'
import { ErrorNote, Field } from '../components/ui'
import { useCurrentCustomer } from './currentCustomer'

export function WhoPage() {
  const { setCustomerId } = useCurrentCustomer()
  const navigate = useNavigate()
  const next = (useLocation().state as { next?: string } | null)?.next ?? '/'
  const [number, setNumber] = useState('')

  const continueAs = (customer: Customer) => { setCustomerId(customer.id); navigate(next) }
  const signUp = useSend((body: object) => api<Customer>('/customers', 'POST', body))
  const find = useSend((id: string) => api<Customer>(`/customers/${id}`))

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    signUp.mutate(Object.fromEntries(new FormData(e.currentTarget)), { onSuccess: continueAs })
  }

  return (
    <>
      <h1>Who is ordering?</h1>
      <div className="two-up">
        <form className="panel" onSubmit={submit}>
          <h2>Sign up</h2>
          <Field label="Full name" error={signUp.error?.fields.fullname}>
            <input name="fullName" required maxLength={100} autoComplete="name" />
          </Field>
          <Field label="Email" error={signUp.error?.fields.email}>
            <input name="email" type="email" required maxLength={254} autoComplete="email" />
          </Field>
          <Field label="Phone" hint="10 digits" error={signUp.error?.fields.phone}>
            <input name="phone" type="tel" required pattern="[0-9]{10}" title="10 digits" autoComplete="tel-national" />
          </Field>
          {signUp.error && Object.keys(signUp.error.fields).length === 0 && <ErrorNote error={signUp.error} />}
          <button className="button-main" disabled={signUp.isPending}>Sign up</button>
        </form>

        <form className="panel" onSubmit={(e) => { e.preventDefault(); find.mutate(number, { onSuccess: continueAs }) }}>
          <h2>Continue as a customer</h2>
          <p className="muted">There is no login in this project. The sample data has customers 1, 2 and 3.</p>
          <Field label="Customer number">
            <input required inputMode="numeric" pattern="[0-9]{1,9}" title="A number" value={number} onChange={(e) => setNumber(e.target.value)} />
          </Field>
          <ErrorNote error={find.error} />
          <button className="button-main" disabled={find.isPending}>Continue</button>
        </form>
      </div>
    </>
  )
}
