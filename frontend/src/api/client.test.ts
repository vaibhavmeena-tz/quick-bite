import { afterEach, describe, expect, it, vi } from 'vitest'
import { api, ApiError, query } from './client'

const reply = (status: number, body: unknown, type = 'application/problem+json') =>
  vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': type } })))
const failure = () => api('/orders').then(() => { throw new Error('should have failed') }, (error: ApiError) => error)

afterEach(() => vi.unstubAllGlobals())

describe('api', () => {
  it('turns a 422 into a message and a list of problems', async () => {
    reply(422, { detail: 'Some dishes cannot be ordered.', problems: ['Lassi is not available right now.'] })
    expect(await failure()).toMatchObject({
      status: 422, message: 'Some dishes cannot be ordered.', problems: ['Lassi is not available right now.'],
    })
  })

  it('turns a 400 into one message per form field', async () => {
    reply(400, { title: 'One or more validation errors occurred.', errors: { FullName: ['Required.'], '$.price': ['Not a number.'] } })
    expect((await failure()).fields).toEqual({ fullname: 'Required.', price: 'Not a number.' })
  })

  it('says so when the API is not running', async () => {
    reply(502, 'Bad gateway', 'text/plain')
    expect((await failure()).message).toContain('Is it running')
  })

  it('accepts an answer without a body', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(null, { status: 204 })))
    expect(await api('/orders/1/status', 'PATCH', {})).toBeUndefined()
  })
})

describe('query', () => {
  it('leaves out filters that are not set', () => {
    expect(query({ city: 'New Delhi', openOnly: false, sortBy: undefined, page: 2 })).toBe('?city=New+Delhi&page=2')
    expect(query({ city: '' })).toBe('')
  })
})
