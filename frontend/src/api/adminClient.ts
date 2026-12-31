import { validAmount } from './approvals'
import type { Identity } from './profile'
export type Area = 'users' | 'roles'
export type Role = { name: string; permissions: string[]; revision?: number }
export type User = {
  uid: string
  username: string
  displayName: string
  roles: string[]
  active: boolean
  revision: number
  brokerageId: string | null
}
export type AuthorityLimit = { uid: string; underwriting: number; claims: number; revision: number }
export type Directory = { limits?: AuthorityLimit[]; users: User[]; roles: Role[]; permissions: string[] }
export type Change = Role | Pick<User, 'uid' | 'roles' | 'active' | 'revision'>
export class AdminFailure extends Error {
  constructor(readonly status: number) {
    super('Administration unavailable')
  }
}
function record(x: unknown): x is Record<string, unknown> {
  return !!x && typeof x === 'object'
}
function text(x: unknown): x is string {
  return typeof x === 'string' && !!x.trim()
}
function list(x: unknown): x is string[] {
  return Array.isArray(x) && x.every(text)
}
function money(value: unknown) {
  return typeof value === 'number' && (value === 0 || validAmount(String(value)))
}
function limit(value: unknown): value is AuthorityLimit {
  return (
    record(value) &&
    text(value.uid) &&
    money(value.underwriting) &&
    money(value.claims) &&
    typeof value.revision === 'number' &&
    Number.isSafeInteger(value.revision) &&
    value.revision >= 0
  )
}
function role(x: unknown): x is Role {
  return record(x) && text(x.name) && list(x.permissions) && Number.isSafeInteger(x.revision)
}
function user(x: unknown): x is User {
  return (
    record(x) &&
    text(x.uid) &&
    typeof x.username === 'string' &&
    text(x.displayName) &&
    list(x.roles) &&
    typeof x.active === 'boolean' &&
    Number.isSafeInteger(x.revision) &&
    (x.brokerageId === null || text(x.brokerageId))
  )
}

export function adminClient(
  identity: Identity,
  session: AbortSignal,
  refresh: () => void,
  expire: () => void,
) {
  async function request(
    area: Area | 'authority',
    signal: AbortSignal,
    change?: Change | AuthorityLimit,
  ): Promise<unknown> {
    const combined = AbortSignal.any([session, signal, AbortSignal.timeout(15000)])
    for (const fresh of [false, true]) {
      combined.throwIfAborted()
      const token = await identity.getIdToken(fresh)
      combined.throwIfAborted()
      const response = await fetch('/api/admin/' + area, {
        method: change ? (change.revision === undefined ? 'POST' : 'PUT') : 'GET',
        signal: combined,
        cache: 'no-store',
        redirect: 'error',
        headers: {
          Authorization: 'Bearer ' + token,
          ...(change ? { 'Content-Type': 'application/json' } : {}),
        },
        body: change ? JSON.stringify(change) : undefined,
      })
      combined.throwIfAborted()
      if (response.status === 401 && change && area === 'authority') break
      if (response.status === 401) continue
      if (response.status !== (change ? 204 : 200)) throw new AdminFailure(response.status)
      if (change) {
        refresh()
        return
      }
      return response.json()
    }
    expire()
    throw new AdminFailure(401)
  }
  return {
    async read(
      area: Area,
      includeRoles: boolean,
      signal: AbortSignal,
      includeLimits = false,
    ): Promise<Directory> {
      const [users, catalog, limits] = await Promise.all([
        area === 'users' ? request('users', signal) : [],
        includeRoles || area === 'roles' ? request('roles', signal) : { roles: [], permissions: [] },
        includeLimits && area === 'users' ? request('authority', signal) : [],
      ])
      if (
        !Array.isArray(limits) ||
        !limits.every(limit) ||
        !Array.isArray(users) ||
        !users.every(user) ||
        !record(catalog) ||
        !Array.isArray(catalog.roles) ||
        !catalog.roles.every(role) ||
        !list(catalog.permissions)
      )
        throw new AdminFailure(502)
      return {
        ...(includeLimits ? { limits } : {}),
        users,
        roles: catalog.roles,
        permissions: catalog.permissions,
      }
    },
    async save(change: Change | AuthorityLimit) {
      await request(
        'underwriting' in change ? 'authority' : 'uid' in change ? 'users' : 'roles',
        session,
        change,
      )
    },
  }
}
export type AdminClient = ReturnType<typeof adminClient>
