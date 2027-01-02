import { type ConfigurationRequest, ConfigurationFailure } from './configurationRequest'
import { record, text } from './products'
import { CombinedDecision } from './underwriting'
import type { Filter } from '../state/underwritingQueue'

export type CaseSummary = {
  quoteReference: string
  applicationReference: string
  assignedTo: string | null
  mine: boolean
  evidenceCount: number
  overdueCount: number
  pendingApproval: boolean
  completed: boolean
  review: boolean
  decision: CombinedDecision
  accepted: boolean
  offered: boolean
}
function count(x: unknown): x is number {
  return typeof x === 'number' && Number.isSafeInteger(x) && x >= 0
}
function valid(item: unknown): item is CaseSummary {
  return (
    record(item) &&
    text(item.quoteReference) &&
    /^QUO-\d+$/.test(item.quoteReference) &&
    text(item.applicationReference) &&
    /^APP-\d+$/.test(item.applicationReference) &&
    (item.assignedTo === null || text(item.assignedTo)) &&
    count(item.evidenceCount) &&
    count(item.overdueCount) &&
    item.overdueCount <= item.evidenceCount &&
    typeof item.decision === 'number' &&
    Object.values(CombinedDecision).includes(item.decision) &&
    ['mine', 'pendingApproval', 'completed', 'review', 'accepted', 'offered'].every(
      (k) => typeof item[k] === 'boolean',
    )
  )
}
export function queueClient(request: ConfigurationRequest) {
  return async function fetchPage(page: number, filter: Filter, signal: AbortSignal) {
    const value = await request('applications/underwriting/queue', signal, JSON.stringify({ page, filter }))
    if (
      !record(value) ||
      value.page !== page ||
      typeof value.hasMore !== 'boolean' ||
      !Array.isArray(value.items) ||
      !value.items.every(valid)
    ) {
      throw new ConfigurationFailure(502, 'Unable to verify the underwriting queue.')
    }
    const items: CaseSummary[] = value.items
    return { items, hasMore: value.hasMore }
  }
}
export type QueueClient = ReturnType<typeof queueClient>
