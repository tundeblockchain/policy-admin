export type Profile = {
  displayName: string
  roles: string[]
  permissions: string[]
  brokerageId: string | null
}

export type Identity = { getIdToken: (refresh?: boolean) => Promise<string> }

function isText(value: unknown): value is string {
  return typeof value === 'string' && !!value.trim()
}

function isList(value: unknown): value is string[] {
  return Array.isArray(value) && value.every(isText)
}

function parseProfile(value: unknown): Profile {
  if (
    !value ||
    typeof value !== 'object' ||
    !('displayName' in value && isText(value.displayName)) ||
    !('roles' in value && isList(value.roles)) ||
    !('permissions' in value && isList(value.permissions)) ||
    !('brokerageId' in value && (value.brokerageId === null || isText(value.brokerageId)))
  ) {
    throw new Error('Invalid profile')
  }
  // Copy only expected fields so untrusted data cannot override session actions.
  return {
    displayName: value.displayName,
    roles: value.roles,
    permissions: value.permissions,
    brokerageId: value.brokerageId,
  }
}

export async function readProfile(identity: Identity, signal: AbortSignal) {
  for (const refresh of [false, true]) {
    signal.throwIfAborted()
    const token = await identity.getIdToken(refresh)
    signal.throwIfAborted()
    const response = await fetch('/api/me', {
      signal: AbortSignal.any([signal, AbortSignal.timeout(15000)]),
      headers: { Authorization: 'Bearer ' + token },
      cache: 'no-store',
      redirect: 'error',
    })
    if (response.status === 401) continue
    if (response.status === 403) return 'denied'
    if (response.status !== 200) throw new Error('Profile unavailable')
    return parseProfile(await response.json())
  }
  return 'expired'
}
