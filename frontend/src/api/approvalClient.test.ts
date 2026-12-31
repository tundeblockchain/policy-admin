import { afterEach, expect, it, vi } from 'vitest'
import { approvalClient } from './approvalClient'
import { validAmount } from './approvals'

afterEach(() => {
  vi.unstubAllGlobals()
})

function setup() {
  const session = new AbortController()
  const fetch = vi.fn()
  vi.stubGlobal('fetch', fetch)
  const expire = vi.fn()
  const identity = { getIdToken: vi.fn().mockResolvedValue('demo') }
  return { api: approvalClient(identity, session.signal, expire, vi.fn()), fetch, expire, session, identity }
}
const proposal = { transaction: 'ClaimPayment', description: 'Synthetic claim', amount: 149.95 } as const
const row = {
  ...proposal,
  id: 'demo',
  status: 'Pending',
  maker: 'maker',
  checker: null,
  canApprove: true,
  revision: 4,
  reason: null,
  changedBy: 'maker',
  dateModified: '2026-12-30T20:00:00Z',
  canReject: false,
  canRefer: false,
  canWithdraw: false,
  canResubmit: false,
}

it('refreshes a token once on read then clears an expired session', async () => {
  const { api, identity, fetch, expire, session } = setup()
  fetch.mockResolvedValue(new Response(null, { status: 401 }))
  await expect(api.list(session.signal)).rejects.toMatchObject({ status: 401 })
  expect(identity.getIdToken.mock.calls).toEqual([[false], [true]])
  expect(expire).toHaveBeenCalledOnce()
})

it('sends the proposal without actor fields and never replays a write after a 401', async () => {
  const { api, fetch, expire } = setup()
  fetch.mockResolvedValue(new Response(null, { status: 401 }))
  await expect(api.submit(proposal)).rejects.toMatchObject({ status: 401 })
  expect(fetch).toHaveBeenCalledExactlyOnceWith(
    '/api/approvals',
    expect.objectContaining({
      method: 'POST',
      body: JSON.stringify(proposal),
      headers: { Authorization: 'Bearer demo', 'Content-Type': 'application/json' },
    }),
  )
  expect(expire).toHaveBeenCalledOnce()
})

it('approves by encoded ID and revision and propagates stale decisions', async () => {
  const { api, fetch } = setup()
  fetch.mockResolvedValue(new Response(null, { status: 409 }))
  await expect(api.decide({ id: 'test/id', revision: 4, action: 'approve' })).rejects.toMatchObject({
    status: 409,
  })
  expect(fetch).toHaveBeenCalledExactlyOnceWith(
    '/api/approvals/test%2Fid/approve',
    expect.objectContaining({ method: 'POST', body: JSON.stringify({ revision: 4 }) }),
  )
})

it('rejects an ill-formed queue and accepts automatic approvals without a checker', async () => {
  const { api, fetch, session } = setup()
  const headers = { 'Approval-Maximum-GBP': '100.00' }
  const approved = { ...row, status: 'Approved', canApprove: false }
  fetch
    .mockResolvedValueOnce(Response.json([{ ...row, canApprove: 'true' }], { headers }))
    .mockResolvedValueOnce(Response.json([approved], { headers }))
  await expect(api.list(session.signal)).rejects.toMatchObject({ status: 502 })
  await expect(api.list(session.signal)).resolves.toEqual({ rows: [approved], maximum: 100 })
})

it('discards a queue response after a session switch', async () => {
  const { api, fetch, session } = setup()
  fetch.mockImplementation(() => {
    session.abort()
    return Promise.resolve(Response.json([row]))
  })
  await expect(api.list(new AbortController().signal)).rejects.toMatchObject({ name: 'AbortError' })
})

it.each(['0', '-1', '2.003', '1e3', 'Infinity', '9007199254740991.99'])(
  'rejects invalid GBP input %s',
  (amount) => {
    expect(validAmount(amount)).toBe(false)
  },
)

it('rejects a number when its JSON representation changes the requested pence', () => {
  expect(validAmount('80000000000000.09')).toBe(false)
  expect(validAmount('0500.10')).toBe(true)
  expect(validAmount('1000000')).toBe(true)
})

it('rejects a missing or imprecise ceiling instead of guessing a limit', async () => {
  const { api, fetch, session } = setup()
  fetch.mockResolvedValueOnce(Response.json([]))
  fetch.mockResolvedValueOnce(Response.json([], { headers: { 'Approval-Maximum-GBP': '1.001' } }))
  await expect(api.list(session.signal)).rejects.toMatchObject({ status: 502 })
  await expect(api.list(session.signal)).rejects.toMatchObject({ status: 502 })
})

it('sends only decision fields and disallows invalid or terminal update flags', async () => {
  const { api, fetch, session } = setup()
  fetch.mockResolvedValueOnce(new Response(null, { status: 204 }))
  await api.decide({ id: 'request', action: 'reject', revision: 4, reason: 'Incorrect amount' })
  expect(fetch).toHaveBeenCalledExactlyOnceWith(
    '/api/approvals/request/reject',
    expect.objectContaining({
      method: 'POST',
      body: JSON.stringify({ revision: 4, reason: 'Incorrect amount' }),
    }),
  )
  const headers = { 'Approval-Maximum-GBP': '1000.00' }
  for (const values of [
    { revision: 0 },
    { revision: 1.5 },
    { canWithdraw: 'false' },
    { dateModified: 'unknown' },
    { status: 'Withdrawn' },
  ]) {
    fetch.mockResolvedValueOnce(Response.json([{ ...row, ...values }], { headers }))
    await expect(api.list(session.signal)).rejects.toMatchObject({ status: 502 })
  }
})
