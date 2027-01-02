import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import type { ApplicationSummary } from './applicationClient'
import { WorkAction, type ActionInput, type WorkSummary } from './underwriting'
import { readWork } from './underwritingChecks'
import { downloadEvidence, encodeFile } from './evidenceFiles'
import type { EvidenceAttachment } from './underwriting'
import { queueClient } from './underwritingQueue'

type Command = { current: WorkSummary; action: WorkAction; input: ActionInput }

export function underwritingClient(request: ConfigurationRequest, manage: boolean, accept: boolean) {
  async function process(summary: ApplicationSummary, signal: AbortSignal, command?: Command) {
    const path = 'applications/' + encodeURIComponent(summary.applicationReference) + '/underwriting/'
    const operation = command ? WorkAction[command.action].toLowerCase() : 'fetch'
    const { file, ...input } = command?.input ?? {}
    const body = command
      ? {
          ...input,
          ...(file ? await encodeFile(file, command.current.maximumBytes, signal) : {}),
          revision: command.current.revision,
          applicationRevision: command.current.applicationRevision,
        }
      : {}
    try {
      const response = await request(path + operation, signal, JSON.stringify(body))
      return readWork(response, summary.customerReferences.length, manage, accept)
    } catch (error) {
      if (error instanceof ConfigurationFailure) {
        if (error.status === 400)
          throw new ConfigurationFailure(
            400,
            file
              ? 'Check the file name, format and contents, then try again.'
              : 'Check the decision, evidence or offer details and try again.',
          )
        if (error.status === 409)
          throw new ConfigurationFailure(
            409,
            'This application or action has changed. Reload before continuing.',
          )
        if (error.status === 404)
          throw new ConfigurationFailure(404, 'The application is no longer available.')
        if (error.status === 403 || error.status === 401) throw error
      }
      // Never replay a write when the outcome cannot be established.
      throw new ConfigurationFailure(
        503,
        'Could not verify the current status. Reload to check any saved changes.',
      )
    }
  }
  async function download(
    summary: ApplicationSummary,
    signal: AbortSignal,
    current: WorkSummary,
    file: EvidenceAttachment,
  ) {
    if (!manage || !current.canManage || !current.attachments.includes(file))
      throw new ConfigurationFailure(403, 'Access denied.')
    const path = 'applications/' + encodeURIComponent(summary.applicationReference) + '/underwriting/'
    await downloadEvidence(request, path, signal, current, file)
  }
  return { manage, process, download, queue: manage ? queueClient(request) : undefined }
}
export type UnderwritingClient = ReturnType<typeof underwritingClient>
