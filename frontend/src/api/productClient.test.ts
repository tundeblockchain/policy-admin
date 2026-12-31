import { afterEach, expect, it, vi } from 'vitest'
import { configurationRequest } from './configurationRequest'
import { productClient } from './productClient'
import { defaults, version } from '../test/productFixture'
afterEach(() => vi.unstubAllGlobals())
function setup() {
  const signal = new AbortController().signal
  const expire = vi.fn()
  const identity = { getIdToken: vi.fn().mockResolvedValue('demo') }
  const reload = vi.fn()
  const client = productClient(configurationRequest(identity, signal, expire, reload))
  return { signal, expire, client, reload }
}
it('refreshes access without retrying a forbidden save', async () => {
  const request = vi.fn().mockResolvedValue(new Response(null, { status: 403 }))
  vi.stubGlobal('fetch', request)
  const { client, signal, reload } = setup()
  await expect(client.saveDraft(version, signal)).rejects.toThrow('Access denied')
  expect(request).toHaveBeenCalledOnce()
  expect(reload).toHaveBeenCalledOnce()
})
it('validates catalogue reads and rejects invalid drafts', async () => {
  const request = vi
    .fn()
    .mockResolvedValueOnce(Response.json({ defaults, versions: [version] }))
    .mockResolvedValueOnce(Response.json({ defaults, versions: [{}] }))
  vi.stubGlobal('fetch', request)
  const { client, signal } = setup()
  expect(await client.fetchCatalog(signal)).toEqual({ defaults, versions: [version] })
  await expect(client.fetchCatalog(signal)).rejects.toThrow()
})
it('never retries an unauthorised write', async () => {
  const request = vi.fn().mockResolvedValue(new Response(null, { status: 401 }))
  vi.stubGlobal('fetch', request)
  const { client, signal, expire } = setup()
  await expect(client.saveDraft(version, signal)).rejects.toThrow()
  expect(request).toHaveBeenCalledOnce()
  expect(expire).toHaveBeenCalledOnce()
})
it('discards a catalogue returned after cancellation', async () => {
  const abort = new AbortController()
  vi.stubGlobal(
    'fetch',
    vi.fn().mockImplementation(() => {
      abort.abort()
      return Promise.resolve(Response.json({ defaults, versions: [] }))
    }),
  )
  await expect(setup().client.fetchCatalog(abort.signal)).rejects.toThrow()
})
