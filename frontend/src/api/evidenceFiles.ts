import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import type { EvidenceAttachment, WorkSummary } from './underwriting'

const fileTypes = new Map([
  ['image/png', /\.png$/i],
  ['image/jpeg', /\.jpe?g$/i],
  ['application/pdf', /\.pdf$/i],
])
const maxNameLength = 120
export const acceptedTypes = [...fileTypes.keys()].join(',')
export function allowedFile(name: string, type: string) {
  return (
    name === name.trim() &&
    !name.startsWith('.') &&
    name.length <= maxNameLength &&
    !/[\p{Cc}\p{Cf}<>:"/\\|?*]/u.test(name) &&
    fileTypes.get(type)?.test(name) === true
  )
}

export function fileError(file: File, limit: number) {
  if (!file.size || file.size > limit) return 'Choose a non-empty file within the size limit.'
  if (!allowedFile(file.name, file.type)) return 'Choose a PDF, PNG or JPEG with a valid filename.'
}

// Convert only when submitting. Do not retain the encoded medical document in UI state.
export async function encodeFile(file: File, limit: number, signal: AbortSignal) {
  const error = fileError(file, limit)
  if (error) throw new ConfigurationFailure(400, error)
  const content = await new Promise<string>((resolve, reject) => {
    const reader = new FileReader()
    const abort = () => reader.abort()
    const fail = () => reject(new ConfigurationFailure(400, 'Select the file again.'))
    signal.throwIfAborted()
    signal.addEventListener('abort', abort, { once: true })
    reader.onloadend = () => signal.removeEventListener('abort', abort)
    reader.onerror = reader.onabort = fail
    reader.onload = () => (typeof reader.result === 'string' ? resolve(reader.result.split(',')[1]) : fail())
    reader.readAsDataURL(file)
  })
  return { content, fileName: file.name, mediaType: file.type }
}

export async function downloadEvidence(
  request: ConfigurationRequest,
  path: string,
  signal: AbortSignal,
  current: WorkSummary,
  file: EvidenceAttachment,
) {
  const body = {
    revision: current.revision,
    applicationRevision: current.applicationRevision,
    relatedRevision: file.revision,
  }
  const blob = await request(path + 'download', signal, JSON.stringify(body), 'evidence')
  signal.throwIfAborted()
  if (
    !(blob instanceof Blob) ||
    blob.type !== file.mediaType ||
    !blob.size ||
    blob.size > current.maximumBytes
  )
    throw new ConfigurationFailure(502, 'Could not verify this file.')
  // Never navigate the browser to uploaded content or render it in the workbench.
  const url = URL.createObjectURL(new Blob([blob], { type: 'application/octet-stream' }))
  try {
    const link = document.createElement('a')
    link.href = url
    link.download = file.fileName
    link.click()
  } finally {
    URL.revokeObjectURL(url)
  }
}
