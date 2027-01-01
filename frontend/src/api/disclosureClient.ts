import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import { DisclosureOperation, readDisclosures, type DisclosureInput } from './disclosures'
import type { ApplicationSummary } from './applicationClient'

export function disclosureClient(request: ConfigurationRequest, medical: boolean) {
  return async function disclosures(
    summary: ApplicationSummary,
    operation: DisclosureOperation,
    signal: AbortSignal,
    revision?: number,
    input?: DisclosureInput,
  ) {
    const path = 'applications/' + encodeURIComponent(summary.applicationReference) + '/disclosures/'
    const action = DisclosureOperation[operation].toLowerCase()
    try {
      const result = await request(path + action, signal, JSON.stringify({ revision, ...input }))
      return readDisclosures(
        result,
        summary.customerReferences.length,
        medical,
        operation === DisclosureOperation.Preview ? input?.life : undefined,
      )
    } catch (error) {
      if (error instanceof ConfigurationFailure) {
        if (error.status === 409)
          throw new ConfigurationFailure(
            409,
            'This draft has changed or cannot be submitted. Reopen the application to review the latest details.',
          )
        if (error.status === 400)
          throw new ConfigurationFailure(400, 'Check the answers and required declarations for each life.')
        if (error.status === 403 || error.status === 401) throw error
        if (error.status === 404)
          throw new ConfigurationFailure(404, 'This application is no longer available.')
      }
      // Save and submit are never replayed when the server result cannot be established.
      throw new ConfigurationFailure(
        503,
        'Cannot verify these disclosures. Reopen the application to check the saved details.',
      )
    }
  }
}
export type DisclosureClient = ReturnType<typeof disclosureClient>
