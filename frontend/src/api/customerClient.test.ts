import { afterEach, it, expect, vi } from 'vitest'
import { customerClient } from './customerClient'
import { readMove } from '../utils/customerForm'

afterEach(() => {
  vi.unstubAllGlobals()
})

function setup() {
  const fetch = vi.fn()
  vi.stubGlobal('fetch', fetch)
  const identity = { getIdToken: vi.fn().mockResolvedValue('synthetic') }
  const active = new AbortController()
  const expire = vi.fn()
  return { fetch, identity, active, expire, client: customerClient(identity, active.signal, expire) }
}

it('encodes searches, refreshes once and validates returned references', async () => {
  const { client, identity, fetch, active } = setup()
  const matches = [{ reference: 'CUS-000123', givenNames: 'Maya', surname: 'Test' }]
  fetch
    .mockResolvedValueOnce(new Response(null, { status: 401 }))
    .mockResolvedValueOnce(Response.json(matches))
  await expect(client.search('A&B', active.signal)).resolves.toEqual(matches)
  expect(fetch).toHaveBeenCalledWith(
    '/api/customers?search=A%26B',
    expect.objectContaining({ method: 'GET' }),
  )
  expect(identity.getIdToken).toHaveBeenLastCalledWith(true)
  fetch.mockResolvedValueOnce(Response.json([{ ...matches[0], reference: '../outside' }]))
  await expect(client.search('', active.signal)).rejects.toMatchObject({ status: 502 })
})

it('rejects a mismatched customer payload and malformed route', async () => {
  const { client, fetch, active } = setup()
  fetch.mockResolvedValueOnce(Response.json({ reference: 'CUS-000011' }))
  await expect(client.get('CUS-000012', active.signal)).rejects.toMatchObject({ status: 502 })
  await expect(client.get('..', active.signal)).rejects.toMatchObject({ status: 404 })
  expect(fetch).toHaveBeenCalledOnce()
})

it('cancels a pending token read on session switch', async () => {
  const { client, active, fetch } = setup()
  const read = client.search('', new AbortController().signal)
  active.abort()
  await expect(read).rejects.toMatchObject({ name: 'AbortError' })
  expect(fetch).not.toHaveBeenCalled()
})

it('never replays an unauthorised address change', async () => {
  const { client, fetch, expire } = setup()
  fetch.mockResolvedValue(new Response(null, { status: 401 }))
  const move = readMove(new FormData())
  await expect(client.move('CUS-000123', move)).rejects.toMatchObject({ status: 401 })
  expect(fetch).toHaveBeenCalledOnce()
  expect(expire).toHaveBeenCalledOnce()
})
