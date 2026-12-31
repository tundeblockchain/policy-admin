import {
  validRelationshipId,
  validRelationships,
  type RelationshipInput,
  type PersonalRelationship,
} from './personalRelationship'
import type { Identity } from './profile'
import {
  hasReference,
  isCustomer,
  isRelationship,
  type Relationship,
  isSummary,
  validReference,
  type Move,
  type Registration,
  type Summary,
} from './customer'

const requestTimeoutMs = 15_000
type MatchRequest = {
  givenNames: string
  surname: string
  dateOfBirth: string
  postcode: string
  effectiveFrom: string
}

export class CustomerError extends Error {
  constructor(readonly status: number) {
    super('Customer request failed')
  }
}

function path(reference: string) {
  if (!validReference(reference)) throw new CustomerError(404)
  return '/' + reference
}

export function customerClient(
  identity: Identity,
  session: AbortSignal,
  expire: () => void,
  recheck: () => void,
) {
  async function request(
    route: string,
    signal: AbortSignal,
    status: number,
    body?: Registration | Move | MatchRequest | RelationshipInput,
    expectedReference?: string,
    method = body ? 'POST' : 'GET',
  ): Promise<unknown> {
    const combined = AbortSignal.any([session, signal, AbortSignal.timeout(requestTimeoutMs)])
    for (const fresh of [false, true]) {
      combined.throwIfAborted()
      const token = await identity.getIdToken(fresh)
      combined.throwIfAborted()
      const response = await fetch('/api/customers' + route, {
        method,
        signal: combined,
        redirect: 'error',
        cache: 'no-store',
        headers: {
          Authorization: 'Bearer ' + token,
          ...(body ? { 'Content-Type': 'application/json' } : {}),
        },
        body: body ? JSON.stringify(body) : undefined,
      })
      combined.throwIfAborted()
      if (response.status === 401) {
        if (body) break
        continue
      }
      if (body && response.status === 403) recheck()
      if (response.status !== status) throw new CustomerError(response.status)
      if (status === 204) return
      const data: unknown = await response.json()
      combined.throwIfAborted()
      if (
        expectedReference &&
        hasReference(data) &&
        expectedReference !== data.reference &&
        response.headers.get('Content-Location') !== '/api/customers/' + data.reference
      )
        throw new CustomerError(502)
      return data
    }
    expire()
    throw new CustomerError(401)
  }
  return {
    async search(query: string, signal: AbortSignal): Promise<Summary[]> {
      const data = await request('?' + new URLSearchParams({ search: query.trim() }).toString(), signal, 200)
      if (!Array.isArray(data) || !data.every(isSummary)) throw new CustomerError(502)
      return data
    },
    async get(reference: string, signal: AbortSignal) {
      const data = await request(path(reference), signal, 200, undefined, reference)
      if (!hasReference(data) || !isCustomer(data, data.reference)) throw new CustomerError(502)
      return data
    },
    async matches(candidate: MatchRequest): Promise<Summary[]> {
      const data = await request('/matches', session, 200, candidate)
      if (!Array.isArray(data) || !data.every(isSummary)) throw new CustomerError(502)
      return data
    },
    async relationships(reference: string, signal: AbortSignal): Promise<Relationship[]> {
      const data = await request(path(reference) + '/relationships', signal, 200)
      if (
        !Array.isArray(data) ||
        !data.every(isRelationship) ||
        data.some((row) => row.reference === reference)
      )
        throw new CustomerError(502)
      return data
    },
    async fetchPersonalRelationships(reference: string, signal: AbortSignal) {
      const data = await request(path(reference) + '/personal-relationships', signal, 200)
      if (!validRelationships(data, reference)) throw new CustomerError(502)
      return data
    },
    async savePersonalRelationship(
      reference: string,
      input: RelationshipInput,
      current?: PersonalRelationship,
    ) {
      const route = path(reference) + '/personal-relationships'
      if (!current) {
        await request(route, session, 204, input)
        return
      }
      if (!validRelationshipId(current.id) || current.relatedReference !== input.relatedReference)
        throw new CustomerError(400)
      const body = { ...input, revision: current.revision }
      await request(route + '/' + current.id, session, 204, body, undefined, 'PUT')
    },
    async register(registration: Registration) {
      const data = await request('', session, 201, registration)
      if (!hasReference(data)) throw new CustomerError(502)
      return data.reference
    },
    async move(reference: string, move: Move) {
      await request(path(reference) + '/addresses', session, 204, move)
    },
  }
}
export type CustomerClient = ReturnType<typeof customerClient>
