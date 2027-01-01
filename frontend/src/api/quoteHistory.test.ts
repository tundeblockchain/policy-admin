import { expect, it, vi } from 'vitest'
import { quoteClient } from './quoteClient'
import { QuoteCommand, QuoteStatus } from './quoteCodes'
import { ConfigurationFailure, configurationRequest } from './configurationRequest'

const signal = new AbortController().signal
const first = 'QUO-000100'
const second = 'QUO-000101'
const row = {
  input: {
    kind: 'Quick',
    proposedStartDate: '2031-01-01',
    termYears: 20,
    frequency: 'Annual',
    lifeCoverGbp: 100000,
    firstLife: { smoker: false, dateOfBirth: '1996-01-01' },
  },
  quote: { reference: first, annualGbp: 150, regularInstalmentGbp: 150, lastInstalmentGbp: 150 },
  expiresAt: '2030-12-31T00:00:00Z',
  revision: 1,
  status: 'Calculated',
}
const duplicate = { ...row, quote: { ...row.quote, reference: second }, parentReference: first }
it('shows the server-calculated age and limits when calculating and revising', async () => {
  const eligibilityMessage = 'The first life is aged 17. This product accepts entry ages 18–65 inclusive.'
  const failure = { failure: 'FirstEntryAge', eligibilityMessage }
  vi.stubGlobal(
    'fetch',
    vi.fn().mockImplementation(() => Promise.resolve(Response.json(failure, { status: 400 }))),
  )
  try {
    const identity = { getIdToken: vi.fn().mockResolvedValue('synthetic') }
    const client = quoteClient(configurationRequest(identity, signal, vi.fn(), vi.fn()))
    const input = { ...row.input, kind: 'Quick', frequency: 'Annual' } as const
    await expect(client.calculate(input, signal)).rejects.toThrow(eligibilityMessage)
    await expect(client.update(first, input, signal)).rejects.toThrow(eligibilityMessage)
  } finally {
    vi.unstubAllGlobals()
  }
})
it('sends a duplicate action without resubmitting source details', async () => {
  const request = vi.fn().mockResolvedValue(duplicate)
  await expect(quoteClient(request).update(first, QuoteCommand.Duplicate, signal)).resolves.toEqual({
    ...duplicate,
    status: QuoteStatus.Calculated,
  })
  expect(request).toHaveBeenCalledWith('quotes/' + first + '/duplicate', signal, '{}')
})
it.each([[row], [row, duplicate], [duplicate, duplicate]])(
  'rejects a partial, reordered or repeated comparison %o',
  async (...rows) => {
    const request = vi.fn().mockResolvedValue(rows)
    await expect(quoteClient(request).fetchRevisions(signal, [second, first])).rejects.toThrow()
  },
)
it('rejects a linked quote that includes an archived birth date', async () => {
  const input = {
    ...row.input,
    kind: 'Full',
    firstLife: { ...row.input.firstLife, customerReference: 'CUS-000001' },
  }
  const request = vi.fn().mockResolvedValue([{ ...row, input }])
  await expect(quoteClient(request).fetchRevisions(signal)).rejects.toThrow('Unable to verify saved quotes')
})
it('offers reload on stale terms without replaying the action', async () => {
  const request = vi
    .fn()
    .mockRejectedValue(new ConfigurationFailure(400, 'Unable to accept', 'InputsChanged'))
  await expect(quoteClient(request).update(first, QuoteCommand.Accept, signal)).rejects.toThrow('Reload')
  expect(request).toHaveBeenCalledTimes(1)
})
it.each(['Unknown', '1', 1])('rejects unexpected wire status %s', async (status) => {
  const request = vi.fn().mockResolvedValue([{ ...row, status }])
  await expect(quoteClient(request).fetchRevisions(signal)).rejects.toThrow('Unknown quote status')
})
