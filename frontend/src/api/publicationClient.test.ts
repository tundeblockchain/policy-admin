import { afterEach, expect, it, vi } from 'vitest'
import { publicationClient } from './publicationClient'
import { publications } from './publications'
import { configurationRequest } from './configurationRequest'
import { pending, rate } from '../test/publicationFixture'
afterEach(() => vi.unstubAllGlobals())
const signal = new AbortController().signal
it('validates the linked product, rate, dates, flags and revision', async () => {
  const client = publicationClient(vi.fn().mockResolvedValue([pending]))
  await expect(client.list(signal)).resolves.toEqual([pending])
  const row = { ...pending, kind: 'Rate', versionId: rate.rateVersionId, rate }
  expect(publications([row])).toBe(true)
  for (const invalid of [
    { rate: null },
    { versionId: 'other' },
    { effectiveTo: '2032-01-01' },
    { rate: { ...rate, productVersionId: 'other' } },
    { revision: 0 },
    { canApprove: 1 },
  ])
    expect(publications([{ ...row, ...invalid }])).toBe(false)
  expect(publications([pending, pending])).toBe(false)
})
it('sends only version identity, then a revisioned decision, and never replays a write', async () => {
  const reload = vi.fn()
  const request = vi
    .fn()
    .mockResolvedValueOnce(new Response(null, { status: 204 }))
    .mockResolvedValueOnce(new Response(null, { status: 409 }))
    .mockResolvedValueOnce(new Response(null, { status: 403 }))
  vi.stubGlobal('fetch', request)
  const client = publicationClient(
    configurationRequest({ getIdToken: vi.fn().mockResolvedValue('synthetic') }, signal, vi.fn(), reload),
  )
  await client.submit(pending, signal)
  expect(request).toHaveBeenCalledWith(
    '/api/publications',
    expect.objectContaining({
      method: 'POST',
      body: JSON.stringify({ kind: 'Product', versionId: pending.versionId }),
    }),
  )
  const decision = { id: pending.id, action: 'approve', revision: 1, reason: null } as const
  await expect(client.decide(decision, signal)).rejects.toThrow('Publication conflict')
  expect(request).toHaveBeenCalledWith(
    '/api/publications/' + pending.id + '/approve',
    expect.objectContaining({ method: 'POST', body: JSON.stringify({ revision: 1, reason: null }) }),
  )
  await expect(client.decide(decision, signal)).rejects.toThrow('Access denied')
  expect(reload).toHaveBeenCalledOnce()
  expect(request).toHaveBeenCalledTimes(3)
})
