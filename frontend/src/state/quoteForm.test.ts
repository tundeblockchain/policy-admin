import { expect, it } from 'vitest'
import { blankQuote, quoteInput } from './quoteForm'
import { bandError, initialForm } from '../utils/productForm'
import { version } from '../test/productFixture'

const joint = {
  ...blankQuote,
  basis: 'Joint',
  term: '20',
  frequency: 'Monthly',
  start: '2031-01-01',
  cover: '280000',
  first: { birth: '1996-01-01', smoking: 'yes' },
  second: { birth: '1995-01-01', smoking: 'no' },
  illness: 'CriticalIllnessAccelerated',
  illnessCover: '10000.01',
}
it('provides each person and benefit without choosing rates or bands in the client', () => {
  expect(quoteInput(joint, 'Quick')).toEqual({
    kind: 'Quick',
    proposedStartDate: joint.start,
    termYears: 20,
    frequency: 'Monthly',
    lifeCoverGbp: 280000,
    firstLife: { dateOfBirth: joint.first.birth, smoker: true },
    secondLife: { dateOfBirth: joint.second.birth, smoker: false },
    criticalIllness: joint.illness,
    criticalIllnessGbp: 10000.01,
  })
  expect(quoteInput({ ...joint, illnessCover: '10000.001' }, 'Quick')).toBeUndefined()
  expect(quoteInput({ ...joint, second: blankQuote.second }, 'Quick')).toBeUndefined()
  expect(quoteInput(joint, 'Full')).toBeUndefined()
})
it('removes hidden inputs and disallows linking one person twice', () => {
  const customer = { relatedReference: 'CUS-000001', displayName: 'Example' }
  const data = { ...joint, first: { ...joint.first, customer }, second: { ...joint.second, customer } }
  expect(quoteInput(data, 'Full')).toBeUndefined()
  const single = quoteInput({ ...data, basis: 'Single', illness: 'None' }, 'Full')
  expect(single?.firstLife).toEqual({ customerReference: customer.relatedReference, smoker: true })
  expect(single).not.toHaveProperty('secondLife')
  expect(single).not.toHaveProperty('criticalIllnessGbp')
})
it('requires increasing, exact bounds for every band except the final remainder', () => {
  const values = { ...initialForm(version), coverBands: 'A, B, C' }
  const error = (...bandUpperLimitsGbp: string[]) => bandError({ ...values, bandUpperLimitsGbp })
  expect(error('100')).toBeTruthy()
  expect(error('100', '100.00')).toBeTruthy()
  expect(error('100', '100.001')).toBeTruthy()
  expect(error('100', '100.01')).toBeUndefined()
})
