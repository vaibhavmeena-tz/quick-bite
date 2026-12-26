import { useSearchParams } from 'react-router'

/** Filters live in the address bar, so Back, reload and sharing a link all keep them. */
export function useFilters() {
  const [params, setParams] = useSearchParams()
  const get = (name: string) => params.get(name) ?? undefined
  const set = (name: string, value: string | number | boolean | undefined) =>
    setParams((previous) => {
      const next = new URLSearchParams(previous)
      if (value === undefined || value === '' || value === false) next.delete(name)
      else next.set(name, String(value))
      if (name !== 'page') next.delete('page') // a new filter starts again at page 1
      return next
    }, { replace: name !== 'page' })
  return { get, set, page: Math.max(1, Number(params.get('page')) || 1) }
}
