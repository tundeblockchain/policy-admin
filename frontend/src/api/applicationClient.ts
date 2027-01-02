import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import { record, text } from './products'
import type { Revision } from './quoteHistory'
import { QuoteStatus } from './quoteCodes'
import { disclosureClient } from './disclosureClient'
import { underwritingClient } from './underwritingClient'

export type ApplicationSummary = {
  applicationReference: string
  quoteReference: string
  expiresAt: string
  proposedStartDate: string
  termYears: number
  lifeCoverGbp: number
  annualGbp: number
  frequency: 'Annual' | 'Monthly'
  customerReferences: string[]
}

function parseSummary(data: unknown, source: Revision): ApplicationSummary {
  const { input, quote } = source
  const lives = input.secondLife ? [input.firstLife, input.secondLife] : [input.firstLife]
  // Only display an exact match for this converted revision, including the order of both lives.
  if (
    !record(data) ||
    !text(data.applicationReference) ||
    data.applicationReference !== source.applicationReference ||
    data.quoteReference !== quote.reference ||
    data.proposedStartDate !== input.proposedStartDate ||
    data.termYears !== input.termYears ||
    data.lifeCoverGbp !== input.lifeCoverGbp ||
    data.annualGbp !== quote.annualGbp ||
    data.frequency !== input.frequency ||
    !text(data.expiresAt) ||
    !Number.isFinite(Date.parse(data.expiresAt)) ||
    !Array.isArray(data.customerReferences) ||
    data.customerReferences.length !== lives.length ||
    !data.customerReferences.every((ref: unknown, index) => {
      const life = lives[index]
      return text(ref) && 'customerReference' in life && ref === life.customerReference
    })
  )
    throw new ConfigurationFailure(502, 'Could not verify the application against this quote.')

  return {
    applicationReference: data.applicationReference,
    quoteReference: quote.reference,
    expiresAt: data.expiresAt,
    proposedStartDate: input.proposedStartDate,
    termYears: input.termYears,
    lifeCoverGbp: input.lifeCoverGbp,
    annualGbp: quote.annualGbp,
    frequency: input.frequency,
    customerReferences: data.customerReferences.map(String),
  }
}

export function applicationClient(
  request: ConfigurationRequest,
  medical = false,
  permissions: readonly string[] = [],
) {
  const manage = medical && permissions.includes('underwriting.manage')
  const accept = permissions.includes('offers.accept')
  return {
    disclosures: disclosureClient(request, medical),
    underwriting: manage || accept ? underwritingClient(request, manage, accept) : undefined,
    async open(source: Revision, signal: AbortSignal) {
      const ref = source.applicationReference
      if (
        source.status !== QuoteStatus.Converted ||
        source.input.kind !== 'Full' ||
        !ref ||
        !/^APP-\d+$/.test(ref)
      )
        throw new ConfigurationFailure(400, 'Choose a converted full quote with an application reference.')
      try {
        const data = await request('applications/' + encodeURIComponent(ref) + '/open', signal, '{}')
        return parseSummary(data, source)
      } catch (error) {
        if (error instanceof ConfigurationFailure) {
          if (error.status === 409)
            throw new ConfigurationFailure(
              409,
              'Ask an administrator to check that exactly one questionnaire is published with compatible rules for this product version, then try again.',
            )
          if (error.status === 404)
            throw new ConfigurationFailure(404, 'The application or a linked customer is unavailable.')
          if (error.status === 403 || error.status === 401 || error.status === 502) throw error
        }
        throw new ConfigurationFailure(503, 'The application could not be opened. Try again.')
      }
    },
  }
}
export type ApplicationClient = ReturnType<typeof applicationClient>
