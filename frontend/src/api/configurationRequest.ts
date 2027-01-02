import type { Identity } from './profile'
const requestTimeoutMs = 30000
const importTimeoutMs = 120000
export class ConfigurationFailure extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly failureCode?: string,
    readonly eligibilityMessage?: string,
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
    responseType: 'json' | 'csv' | 'evidence' = 'json',
  ): Promise<unknown> {
    const timeout = body instanceof FormData || responseType === 'csv' ? importTimeoutMs : requestTimeoutMs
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
          problem &&
            typeof problem === 'object' &&
            'failure' in problem &&
            typeof problem.failure === 'string'
            ? problem.failure
            : undefined,
          problem &&
            typeof problem === 'object' &&
            'eligibilityMessage' in problem &&
            typeof problem.eligibilityMessage === 'string' &&
            problem.eligibilityMessage.trim()
            ? problem.eligibilityMessage
            : undefined,
        )
      }
      if (!response.ok)
        throw new ConfigurationFailure(
          response.status,
          'Request failed. Check the saved versions before trying again.',
        )
      if (response.status === 204) return undefined
      if (
        responseType === 'csv' &&
        response.headers.get('Content-Type')?.split(';')[0].trim().toLowerCase() !== 'text/csv'
      )
        throw new ConfigurationFailure(502, 'The download was not a CSV file.')
      const result: unknown = responseType !== 'json' ? await response.blob() : await response.json()
      combined.throwIfAborted()
      return result
    }
    expire()
    throw new ConfigurationFailure(401, 'Session expired.')
  }
}
export type ConfigurationRequest = ReturnType<typeof configurationRequest>
