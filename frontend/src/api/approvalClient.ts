import type { Decision } from './approvalActions'
import { validAmount, isApproval, type Approval, type Proposal } from './approvals'
import type { Identity } from './profile'

const requestTimeoutMs = 15_000
export type Queue = { rows: Approval[]; maximum: number }

export class ApprovalFailure extends Error {
  constructor(readonly status: number) {
    super('Approval request failed')
  }
}

export function approvalClient(
  identity: Identity,
  session: AbortSignal,
  expire: () => void,
  recheck: () => void,
) {
  async function request(signal: AbortSignal, write?: Proposal | Omit<Decision, 'id' | 'action'>, path = '') {
    const combined = AbortSignal.any([session, signal, AbortSignal.timeout(requestTimeoutMs)])
    const body = typeof write === 'object' ? JSON.stringify(write) : undefined
    // Retry only reads. A dropped response may already have committed a decision.
    for (const fresh of write === undefined ? [false, true] : [false]) {
      combined.throwIfAborted()
      const token = await identity.getIdToken(fresh)
      combined.throwIfAborted()
      const response = await fetch('/api/approvals' + path, {
        signal: combined,
        method: write === undefined ? 'GET' : 'POST',
        headers: {
          Authorization: 'Bearer ' + token,
          ...(body ? { 'Content-Type': 'application/json' } : {}),
        },
        body,
        cache: 'no-store',
        redirect: 'error',
      })
      combined.throwIfAborted()
      if (response.status === 401) continue
      if (response.status !== (write === undefined ? 200 : 204)) throw new ApprovalFailure(response.status)
      return response
    }
    expire()
    throw new ApprovalFailure(401)
  }

  return {
    recheck,
    async list(signal: AbortSignal): Promise<Queue> {
      const response = await request(signal)
      const limit = response.headers.get('Approval-Maximum-GBP')
      const rows: unknown = await response.json()
      session.throwIfAborted()
      signal.throwIfAborted()
      if (
        !limit ||
        !validAmount(limit) ||
        !Array.isArray(rows) ||
        !rows.every(isApproval) ||
        new Set(rows.map((r) => r.id)).size !== rows.length
      )
        throw new ApprovalFailure(502)
      return { rows, maximum: Number(limit) }
    },
    async submit(proposal: Proposal) {
      await request(session, proposal)
    },
    async decide({ id, action, ...body }: Decision) {
      await request(session, body, '/' + encodeURIComponent(id) + '/' + action)
    },
  }
}
export type ApprovalClient = ReturnType<typeof approvalClient>
