import { afterEach, it, expect, vi } from 'vitest'
import { customerClient } from './customerClient'
import type { RelationshipInput } from './personalRelationship'

const reference = 'CUS-000001'
const route = '/api/customers/' + reference + '/personal-relationships'
const input: RelationshipInput = {
  relatedReference: 'CUS-000002',
  type: 'Parent',
  effectiveFrom: '2026-01-10',
  effectiveUntilExclusive: null,
}
const row = {
  ...input,
  id: 'a94e7345-2357-4871-8991-ac6d90b59327',
  revision: '13',
  displayName: 'Jamie Shaw',
}

function setup() {
  const fetch = vi.fn()
  vi.stubGlobal('fetch', fetch)
  const identity = { getIdToken: vi.fn().mockResolvedValue('synthetic') }
  const { signal } = new AbortController()
  const expire = vi.fn()
  const client = customerClient(identity, signal, expire, vi.fn())
  return { client, fetch, signal, expire }
}

afterEach(() => {
  vi.unstubAllGlobals()
})

it('checks inbound personal links before offering edits', async () => {
  const { client, fetch, signal } = setup()
  fetch.mockResolvedValueOnce(Response.json([row]))
  await expect(client.fetchPersonalRelationships(reference, signal)).resolves.toEqual([row])
  expect(fetch).toHaveBeenCalledWith(route, expect.objectContaining({ method: 'GET' }))
  for (const bad of [
    [row, row],
    [{ ...row, relatedReference: reference }],
    [{ ...row, type: 'Private' }],
    [{ ...row, effectiveFrom: '2026-02-30' }],
    [{ ...row, effectiveUntilExclusive: row.effectiveFrom }],
    [{ ...row, id: '../outside' }],
    [{ ...row, revision: 1 }],
  ]) {
    fetch.mockResolvedValueOnce(Response.json(bad))
    await expect(client.fetchPersonalRelationships(reference, signal)).rejects.toMatchObject({ status: 502 })
  }
})

it('sends a revision only when updating and never replays an unauthorised write', async () => {
  const { client, fetch, expire } = setup()
  fetch
    .mockResolvedValueOnce(new Response(null, { status: 204 }))
    .mockResolvedValue(new Response(null, { status: 401 }))
  await client.savePersonalRelationship(reference, input)
  expect(fetch).toHaveBeenCalledWith(
    route,
    expect.objectContaining({ method: 'POST', body: JSON.stringify(input) }),
  )
  await expect(client.savePersonalRelationship(reference, input, row)).rejects.toMatchObject({ status: 401 })
  expect(fetch).toHaveBeenLastCalledWith(
    route + '/' + row.id,
    expect.objectContaining({ method: 'PUT', body: JSON.stringify({ ...input, revision: row.revision }) }),
  )
  expect(fetch).toHaveBeenCalledTimes(2)
  expect(expire).toHaveBeenCalledOnce()
})

it('rejects edits to a different person before any network request', async () => {
  const { client, fetch } = setup()
  await expect(
    client.savePersonalRelationship(reference, { ...input, relatedReference: 'CUS-999999' }, row),
  ).rejects.toMatchObject({ status: 400 })
  expect(fetch).not.toHaveBeenCalled()
})
