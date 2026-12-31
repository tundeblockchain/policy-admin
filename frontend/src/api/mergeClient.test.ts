import { it, expect, afterEach, vi } from 'vitest'
import { mergeClient } from './mergeClient'
import type { Profile } from './profile'

const admin = {
  displayName: 'Test',
  roles: ['System Administrator'],
  permissions: ['customers.fetch', 'customers.edit'],
  brokerageId: null,
}
const checker = { ...admin, roles: ['Staff'], permissions: ['customers.fetch', 'customers.approve'] }
function setup(profile: Profile) {
  const fetch = vi.fn()
  vi.stubGlobal('fetch', fetch)
  const expire = vi.fn()
  const identity = { getIdToken: vi.fn().mockResolvedValue('synthetic') }
  const { signal } = new AbortController()
  return { fetch, expire, signal, client: mergeClient(identity, profile, signal, expire, vi.fn()) }
}
afterEach(() => {
  vi.unstubAllGlobals()
})

it('separates proposing and checking privileges and hides the workspace from brokers', () => {
  expect(setup(admin).client).toMatchObject({ propose: true, decide: false })
  expect(setup(checker).client).toMatchObject({ propose: false, decide: true })
  expect(setup({ ...admin, roles: ['Staff'] }).client).toBeUndefined()
  expect(setup({ ...admin, brokerageId: 'example' }).client).toBeUndefined()
  expect(setup({ ...checker, permissions: ['customers.approve'] }).client).toBeUndefined()
})

it('does not replay a decision after authentication failure', async () => {
  const { fetch, expire, client } = setup(checker)
  fetch.mockResolvedValue(new Response(null, { status: 401 }))
  await expect(
    client?.act({ id: '3', revision: '16', action: 'reject', reason: 'Mismatch' }),
  ).rejects.toMatchObject({ status: 401 })
  expect(fetch).toHaveBeenCalledOnce()
  expect(fetch).toHaveBeenCalledWith(
    '/api/customers/merges/3/reject',
    expect.objectContaining({ method: 'POST', body: JSON.stringify({ revision: '16', reason: 'Mismatch' }) }),
  )
  expect(expire).toHaveBeenCalledOnce()
})
it('accepts a stale comparison only when non-actionable and rejects unknown conflict fields', async () => {
  const { client, fetch, signal } = setup(checker)
  const stale = {
    id: '3',
    revision: '16',
    makerName: 'Test maker',
    canDecide: false,
    choices: { 'contact.email': 'survivor' },
    comparison: null,
  }
  fetch.mockResolvedValueOnce(Response.json([stale]))
  await expect(client?.list(signal)).resolves.toEqual([stale])
  for (const change of [{ canDecide: true }, { choices: { unexpected: 'survivor' } }, { id: '..' }]) {
    fetch.mockResolvedValueOnce(Response.json([{ ...stale, ...change }]))
    await expect(client?.list(signal)).rejects.toMatchObject({ status: 502 })
  }
})
it('rejects malformed references before comparing and invalid server data after a read', async () => {
  const { client, fetch, signal } = setup(admin)
  const pair = { survivor: 'CUS-000001', duplicate: 'CUS-000002' }
  await expect(client?.compare({ ...pair, survivor: pair.duplicate }, signal)).rejects.toMatchObject({
    status: 400,
  })
  expect(fetch).not.toHaveBeenCalled()
  fetch.mockResolvedValueOnce(Response.json({}))
  await expect(client?.compare(pair, signal)).rejects.toMatchObject({ status: 502 })
  expect(fetch).toHaveBeenCalledWith(
    '/api/customers/merges/compare?survivor=CUS-000001&duplicate=CUS-000002',
    expect.objectContaining({ method: 'GET' }),
  )
})
