import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import { validQuote, type QuoteInput } from './quotes'
import { quoteHistory } from './quoteHistory'

const messages: Record<string, string> = {
  MissingConfiguration: 'No published product, rate table and formula combination covers this start date.',
  MissingCoverBands: 'Cover bands have not been configured for this amount.',
  Configuration: 'The pricing configuration is unavailable for this date.',
  Lives: 'Check the selected lives and cover basis.',
  FirstEntryAge: 'The first life is outside the permitted entry ages.',
  SecondEntryAge: 'The second life is outside the permitted entry ages.',
  FirstExpiryAge: 'The first life would exceed the maximum age at expiry.',
  SecondExpiryAge: 'The second life would exceed the maximum age at expiry.',
  Term: 'The term is outside the permitted range.',
  Precision: 'Enter amounts to the nearest penny.',
  Cover: 'Check the life cover amount against the product limits.',
  CriticalIllness: 'Check the critical illness option and cover amount.',
  MissingRate: 'No applicable rate is available for these terms.',
  MissingJointRate: 'No joint-life rate is available for these terms.',
  AmountOutOfRange: 'The amount is outside the permitted range.',
}
export function quoteClient(request: ConfigurationRequest) {
  return {
    ...quoteHistory(request, messages),
    async calculate(input: QuoteInput, signal: AbortSignal) {
      try {
        const data = await request('quotes', signal, JSON.stringify(input))
        if (!validQuote(data)) throw new ConfigurationFailure(502, 'Unable to verify the quotation response.')
        return data
      } catch (error) {
        if (error instanceof ConfigurationFailure) {
          if (error.status === 404)
            throw new ConfigurationFailure(
              404,
              'A linked customer is unavailable. Select the customer again.',
            )
          if (error.status === 400) {
            const code = error.failureCode
            const message =
              code && Object.hasOwn(messages, code)
                ? messages[code]
                : 'Unable to calculate a premium. Check the quotation details.'
            // The server uses the product effective on the proposed start date, including for linked lives.
            throw new ConfigurationFailure(400, error.eligibilityMessage ?? message)
          }
          if (error.status === 403) throw error
        }
        // A failed response can follow a committed calculation. Do not replay it automatically.
        throw new ConfigurationFailure(
          503,
          'Could not confirm the calculation. Check whether a quote was created before trying again.',
        )
      }
    },
  }
}
export type QuoteClient = ReturnType<typeof quoteClient>
