import type { ReactNode } from 'react'
import { useEffect, useRef } from 'react'
import type { ApiError } from '../api/client'
import { STATUSES, type OrderStatus } from '../api/types'

export function ErrorNote({ error, onRetry }: { error: ApiError | null; onRetry?: () => void }) {
  if (!error) return null
  // Messages for fields the form does not show would otherwise be lost, so list them here too.
  const lines = [...error.problems, ...Object.values(error.fields)]
  return (
    <div className="note note-error" role="alert">
      <p>{error.message}</p>
      {lines.length > 0 && <ul>{lines.map((line) => <li key={line}>{line}</li>)}</ul>}
      {onRetry && <button className="button-quiet" onClick={onRetry}>Try again</button>}
    </div>
  )
}

interface LoadState<T> {
  data: T | undefined
  error: ApiError | null
  refetch: () => void
}

/** Loading, failed or ready: every screen that loads something handles all three through here. */
export function Loaded<T>({ from, children }: { from: LoadState<T>; children: (data: T) => ReactNode }) {
  if (from.data !== undefined) return children(from.data)
  if (from.error) return <ErrorNote error={from.error} onRetry={from.error.status === 404 ? undefined : from.refetch} />
  return <p className="muted" role="status">Loading…</p>
}

export function Empty({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="empty">
      <p className="empty-title">{title}</p>
      {children}
    </div>
  )
}

/** The square mark printed on food in India: green dot for vegetarian, brown triangle for not. */
export function VegMark({ vegetarian }: { vegetarian: boolean }) {
  const label = vegetarian ? 'Vegetarian' : 'Not vegetarian'
  return (
    <svg className={vegetarian ? 'mark mark-veg' : 'mark mark-nonveg'} viewBox="0 0 16 16" role="img" aria-label={label}>
      <title>{label}</title>
      <rect x="1" y="1" width="14" height="14" rx="1" fill="none" stroke="currentColor" strokeWidth="2" />
      {vegetarian ? <circle cx="8" cy="8" r="3.4" fill="currentColor" /> : <path d="M8 4.4 11.8 11H4.2z" fill="currentColor" />}
    </svg>
  )
}

export const StatusTag = ({ status }: { status: OrderStatus }) => (
  <span className={`tag tag-${status.toLowerCase()}`}>{STATUSES[status]}</span>
)

export const OpenTag = ({ open }: { open: boolean }) => (
  <span className={open ? 'tag tag-open' : 'tag tag-closed'}>{open ? 'Open' : 'Closed'}</span>
)

export function Pager({ page, totalPages = 1, onChange }: { page: number; totalPages?: number; onChange: (page: number) => void }) {
  if (totalPages <= 1) return null
  return (
    <nav className="pager" aria-label="Pages">
      <button className="button-quiet" disabled={page <= 1} onClick={() => onChange(page - 1)}>Previous</button>
      <span>Page {page} of {totalPages}</span>
      <button className="button-quiet" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>Next</button>
    </nav>
  )
}

/** A label, its input, and what the API said was wrong with it. */
export function Field({ label, error, hint, children }: { label: string; error?: string; hint?: string; children: ReactNode }) {
  return (
    <label className={error ? 'field field-bad' : 'field'}>
      <span>{label}</span>
      {children}
      {error ? <small className="field-error">{error}</small> : hint && <small className="muted">{hint}</small>}
    </label>
  )
}

export function Switch({ checked, disabled, label, onChange }: {
  checked: boolean
  disabled?: boolean
  label: string
  onChange: (checked: boolean) => void
}) {
  return (
    <label className="switch">
      <input type="checkbox" role="switch" checked={checked} disabled={disabled} onChange={(e) => onChange(e.target.checked)} />
      <span>{label}</span>
    </label>
  )
}

/** The browser's own dialog: it already traps focus and closes on Escape. */
export function Dialog({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current
    dialog?.showModal()
    return () => dialog?.close()
  }, [])
  return (
    <dialog ref={ref} aria-label={title} onCancel={(e) => { e.preventDefault(); onClose() }}>
      <h2>{title}</h2>
      {children}
    </dialog>
  )
}
