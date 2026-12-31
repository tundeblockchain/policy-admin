import type { Identity } from './profile'
const requestTimeoutMs = 30000
const importTimeoutMs = 120000
export class ConfigurationFailure extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message)
  }
}
export function configurationRequest(
  identity: Identity,
  session: AbortSignal,
  expire: () => void,
  reload: () => void,
) {
  return async function request(
    path: string,
    signal: AbortSignal,
    body?: string | FormData,
  ): Promise<unknown> {
    const timeout = body instanceof FormData ? importTimeoutMs : requestTimeoutMs
    const combined = AbortSignal.any([session, signal, AbortSignal.timeout(timeout)])
    for (const refresh of [false, true]) {
      combined.throwIfAborted()
      const token = await identity.getIdToken(refresh)
      combined.throwIfAborted()
      const response = await fetch('/api/' + path, {
        signal: combined,
        method: body ? 'POST' : 'GET',
        body,
        cache: 'no-store',
        redirect: 'error',
        headers: {
          Authorization: 'Bearer ' + token,
          ...(typeof body === 'string' ? { 'Content-Type': 'application/json' } : {}),
        },
      })
      combined.throwIfAborted()
      if (response.status === 401) {
        if (body) break
        continue
      }
      if (response.status === 403) {
        reload()
        throw new ConfigurationFailure(403, 'Access denied.')
      }
      if (response.status === 400) {
        const problem: unknown = await response.json().catch(() => null)
        throw new ConfigurationFailure(
          400,
          problem && typeof problem === 'object' && 'title' in problem && typeof problem.title === 'string'
            ? problem.title
            : 'Check the entered values and try again.',
        )
      }
      if (!response.ok)
        throw new ConfigurationFailure(
          response.status,
          'Request failed. Check the saved versions before trying again.',
        )
      const result: unknown = await response.json()
      combined.throwIfAborted()
      return result
    }
    expire()
    throw new ConfigurationFailure(401, 'Session expired.')
  }
}
export type ConfigurationRequest = ReturnType<typeof configurationRequest>
