import { date, record, text } from './products'
import { validQuote, type Quote, type QuoteInput } from './quotes'
import { amount } from './formulas'
import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'

import { QuoteCommand, QuoteStatus, commandRoute, statuses, type SimpleCommand } from './quoteCodes'
export type Revision = {
  input: QuoteInput
  quote: Quote
  status: QuoteStatus
  revision: number
  expiresAt: string
  applicationReference?: string | null
  parentReference?: string | null
}
function validLife(life: unknown, full: boolean) {
  if (!record(life) || typeof life.smoker !== 'boolean') return false
  return full
    ? text(life.customerReference) && life.dateOfBirth == null
    : date(life.dateOfBirth) && life.customerReference == null
}
function validInput(input: unknown): input is QuoteInput {
  if (!record(input)) return false
  const full = input.kind === 'Full'
  return (
    (full || input.kind === 'Quick') &&
    date(input.proposedStartDate) &&
    validLife(input.firstLife, full) &&
    (input.secondLife == null || validLife(input.secondLife, full)) &&
    (input.frequency === 'Annual' || input.frequency === 'Monthly') &&
    typeof input.termYears === 'number' &&
    Number.isSafeInteger(input.termYears) &&
    input.termYears > 0 &&
    amount(input.lifeCoverGbp) &&
    (input.criticalIllness == null
      ? input.criticalIllnessGbp == null
      : (input.criticalIllness === 'CriticalIllnessAdditional' ||
          input.criticalIllness === 'CriticalIllnessAccelerated') &&
        amount(input.criticalIllnessGbp))
  )
}

function parseRevision(value: unknown): Revision {
  if (
    !record(value) ||
    !validQuote(value.quote) ||
    !validInput(value.input) ||
    !text(value.expiresAt) ||
    !Number.isFinite(Date.parse(value.expiresAt)) ||
    typeof value.revision !== 'number' ||
    !Number.isSafeInteger(value.revision) ||
    value.revision < 1 ||
    !(
      value.parentReference == null ||
      (text(value.parentReference) && /^QUO-\d+$/.test(value.parentReference))
    ) ||
    !(value.applicationReference == null || text(value.applicationReference))
  )
    throw new ConfigurationFailure(502, 'Unable to verify saved quotes.')
  const status = statuses.find((item) => QuoteStatus[item] === value.status)
  if (status === undefined) throw new ConfigurationFailure(502, 'Unknown quote status.')
  const input = value.input
  return {
    quote: value.quote,
    input,
    status,
    revision: value.revision,
    expiresAt: value.expiresAt,
    applicationReference: value.applicationReference,
    parentReference: value.parentReference,
  }
}

export function quoteHistory(request: ConfigurationRequest, pricingErrors: Record<string, string>) {
  return {
    async fetchRevisions(this: void, signal: AbortSignal, filter?: string[] | string) {
      const query = new URLSearchParams()
      const references = Array.isArray(filter) ? filter : undefined
      if (references?.length === 0) throw new ConfigurationFailure(400, 'Select quotes to compare.')
      if (typeof filter === 'string') query.set('customerReference', filter)
      references?.forEach((reference) => query.append('references', reference))
      const data = await request(filter !== undefined ? 'quotes?' + query.toString() : 'quotes', signal)
      if (!Array.isArray(data)) throw new ConfigurationFailure(502, 'Unable to verify saved quotes.')
      const rows = data.map(parseRevision)
      if (new Set(rows.map((row) => row.quote.reference)).size !== rows.length)
        throw new ConfigurationFailure(502, 'Duplicate quote reference.')
      if (
        references &&
        (references.length !== rows.length ||
          rows.some((row, index) => row.quote.reference !== references[index]))
      )
        throw new ConfigurationFailure(502, 'Unable to verify comparison order.')
      return rows
    },
    async update(reference: string, command: SimpleCommand | QuoteInput, signal: AbortSignal) {
      const action = commandRoute(typeof command === 'number' ? command : QuoteCommand.Revise)
      const body = typeof command === 'number' ? '{}' : JSON.stringify(command)
      const path = 'quotes/' + encodeURIComponent(reference) + '/' + action
      try {
        return parseRevision(await request(path, signal, body))
      } catch (error) {
        // A rejected transition must never trigger an automatic second write.
        if (!(error instanceof ConfigurationFailure)) throw error
        if (error.status === 404)
          throw new ConfigurationFailure(404, 'The quote or a linked customer is unavailable.')
        if (error.status !== 400) throw error
        if (error.eligibilityMessage) throw new ConfigurationFailure(400, error.eligibilityMessage)
        const code = error.failureCode
        if (code === 'InvalidAction' || code === 'InputsChanged')
          throw new ConfigurationFailure(
            400,
            'The terms or status have changed. Reload to review available actions.',
          )
        throw new ConfigurationFailure(
          400,
          code && Object.hasOwn(pricingErrors, code)
            ? pricingErrors[code]
            : 'Check the quote details before trying again.',
        )
      }
    },
  }
}
