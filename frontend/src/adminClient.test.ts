import { afterEach, expect, it, vi } from 'vitest'
import { adminClient } from './adminClient'
afterEach(() => {
  vi.unstubAllGlobals()
})

it('accepts legacy users awaiting username setup', async () => {
  const { client, fetch, signal } = setup()
  const legacy = {
    uid: '1',
    username: '',
    displayName: 'Sam',
    roles: [],
    brokerageId: null,
    active: false,
    revision: 1,
  }
  fetch.mockResolvedValueOnce(Response.json([legacy]))
  await expect(client.read('users', false, signal)).resolves.toMatchObject({ users: [legacy] })
})

function setup() {
  const fetch = vi.fn()
  vi.stubGlobal('fetch', fetch)
  const expire = vi.fn()
  const refresh = vi.fn()
  const identity = { getIdToken: vi.fn().mockResolvedValue('synthetic') }
  const { signal } = new AbortController()
  return { client: adminClient(identity, signal, refresh, expire), refresh, expire, fetch, identity, signal }
}

it('refreshes profile only after committed changes', async () => {
  const { client, refresh, fetch } = setup()
  fetch
    .mockResolvedValueOnce(new Response(null, { status: 409 }))
    .mockResolvedValueOnce(new Response(null, { status: 204 }))
  const change = { name: 'Reviewer', permissions: ['roles.fetch'], revision: 1 }
  await expect(client.save(change)).rejects.toMatchObject({ status: 409 })
  expect(refresh).not.toHaveBeenCalled()
  await client.save(change)
  expect(fetch).toHaveBeenCalledWith(
    '/api/admin/roles',
    expect.objectContaining({
      method: 'PUT',
      body: JSON.stringify(change),
      headers: { Authorization: 'Bearer synthetic', 'Content-Type': 'application/json' },
    }),
  )
  expect(refresh).toHaveBeenCalledOnce()
})

it('rejects malformed results and expires after two unauthorized reads', async () => {
  const { client, expire, fetch, signal } = setup()
  fetch
    .mockResolvedValueOnce(Response.json([{ active: true }]))
    .mockResolvedValue(new Response(null, { status: 401 }))
  await expect(client.read('users', false, signal)).rejects.toMatchObject({ status: 502 })
  await expect(client.read('users', false, signal)).rejects.toMatchObject({ status: 401 })
  expect(fetch).toHaveBeenCalledTimes(3)
  expect(expire).toHaveBeenCalledOnce()
})
