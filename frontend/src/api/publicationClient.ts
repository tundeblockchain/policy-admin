import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import { publications, type Command, type Target } from './publications'

const path = 'publications'
export type Decision = { id: string; action: Command; revision: number; reason: string | null }
export function publicationClient(request: ConfigurationRequest) {
  async function write(route: string, body: unknown, signal: AbortSignal) {
    try {
      const result = await request(route, signal, JSON.stringify(body))
      if (result !== undefined) throw new Error('Invalid acknowledgement')
    } catch (error) {
      if (error instanceof ConfigurationFailure && error.status === 409)
        throw new ConfigurationFailure(
          409,
          'Publication conflict. Refresh the versions and check the request status, product and effective dates.',
        )
      throw error
    }
  }
  return {
    async list(this: void, signal: AbortSignal) {
      const result = await request(path, signal)
      if (!publications(result)) throw new Error('Invalid publications')
      return result
    },
    submit({ kind, versionId }: Target, signal: AbortSignal) {
      return write(path, { kind, versionId }, signal)
    },
    decide({ id, action, revision, reason }: Decision, signal: AbortSignal) {
      return write(path + '/' + encodeURIComponent(id) + '/' + action, { revision, reason }, signal)
    },
  }
}
export type PublicationClient = ReturnType<typeof publicationClient>
