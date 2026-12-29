import { afterEach, expect, it, vi } from 'vitest'
import { readProfile } from './profile'

afterEach(() => vi.unstubAllGlobals())

const identity = { getIdToken: (refresh?: boolean) => Promise.resolve(refresh ? 'second' : 'first') }
const broker = {
  displayName: 'Alex',
  roles: ['Broker'],
  permissions: ['dashboard.view'],
  brokerageId: 'demo-brokerage-a',
}

it('refreshes once on 401 and sends the new ID token on the profile read', async () => {
  const request = vi
    .fn()
    .mockResolvedValueOnce(new Response(null, { status: 401 }))
    .mockResolvedValueOnce(Response.json({ ...broker, status: 'denied' }))
  vi.stubGlobal('fetch', request)
  expect(await readProfile(identity, new AbortController().signal)).toEqual(broker)
  for (const [index, token] of ['first', 'second'].entries()) {
    expect(request).toHaveBeenNthCalledWith(
      index + 1,
      '/api/me',
      expect.objectContaining({ headers: { Authorization: 'Bearer ' + token }, cache: 'no-store' }),
    )
  }
})

it.each([
  [403, 'denied', 1],
  [401, 'expired', 2],
] as const)('handles %i without looping', async (status, result, calls) => {
  const request = vi.fn().mockResolvedValue(new Response(null, { status }))
  vi.stubGlobal('fetch', request)
  expect(await readProfile(identity, new AbortController().signal)).toBe(result)
  expect(request).toHaveBeenCalledTimes(calls)
})

it.each([
  new Response(null, { status: 503 }),
  Response.json({ ...broker, permissions: 'all' }),
  Response.json({ ...broker, roles: [null] }),
])('rejects unavailable and malformed responses', async (response) => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response))
  await expect(readProfile(identity, new AbortController().signal)).rejects.toThrow()
})
