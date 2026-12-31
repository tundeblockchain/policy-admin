import type { Identity, Profile } from './profile'
import {
  comparison,
  review,
  type Proposal,
  type Pair,
  type MergeDecision,
  type MergeReview,
} from './customerMerge'
import { validReference } from './customer'
import { CustomerError } from './customerClient'

const requestTimeoutMs = 15_000
export function mergeClient(
  identity: Identity,
  profile: Profile,
  session: AbortSignal,
  expire: () => void,
  recheck: () => void,
) {
  if (profile.brokerageId !== null || !profile.permissions.includes('customers.fetch')) return
  const propose =
    profile.roles.includes('System Administrator') && profile.permissions.includes('customers.edit')
  const decide = profile.permissions.includes('customers.approve')
  if (!propose && !decide) return
  async function request(path: string, signal: AbortSignal, write?: object): Promise<unknown> {
    const combined = AbortSignal.any([session, signal, AbortSignal.timeout(requestTimeoutMs)])
    for (const fresh of write ? [false] : [false, true]) {
      combined.throwIfAborted()
      const token = await identity.getIdToken(fresh)
      combined.throwIfAborted()
      const response = await fetch('/api/customers/merges' + path, {
        signal: combined,
        method: write ? 'POST' : 'GET',
        cache: 'no-store',
        redirect: 'error',
        headers: {
          Authorization: 'Bearer ' + token,
          ...(write ? { 'Content-Type': 'application/json' } : {}),
        },
        body: write ? JSON.stringify(write) : undefined,
      })
      combined.throwIfAborted()
      if (response.status === 401) continue
      if (response.status === 403) recheck()
      if (response.status !== (write ? 204 : 200)) throw new CustomerError(response.status)
      if (write) return
      const data: unknown = await response.json()
      combined.throwIfAborted()
      return data
    }
    expire()
    throw new CustomerError(401)
  }
  return {
    propose,
    decide,
    async compare({ survivor, duplicate }: Pair, signal: AbortSignal) {
      if (!validReference(survivor) || !validReference(duplicate) || survivor === duplicate)
        throw new CustomerError(400)
      const data = await request(
        '/compare?' + new URLSearchParams({ survivor, duplicate }).toString(),
        signal,
      )
      if (!comparison(data) || data.survivor.reference !== survivor || data.duplicate.reference !== duplicate)
        throw new CustomerError(502)
      return data
    },
    async submit(proposal: Proposal) {
      await request('', session, proposal)
    },
    async list(signal: AbortSignal): Promise<MergeReview[]> {
      const rows = await request('', signal)
      if (
        !Array.isArray(rows) ||
        !rows.every(review) ||
        new Set(rows.map((row) => row.id)).size !== rows.length
      )
        throw new CustomerError(502)
      return rows
    },
    async act({ id, action, ...body }: MergeDecision) {
      await request('/' + encodeURIComponent(id) + '/' + action, session, body)
    },
  }
}
export type MergeClient = NonNullable<ReturnType<typeof mergeClient>>
