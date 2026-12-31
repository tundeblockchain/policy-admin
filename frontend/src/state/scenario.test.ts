import { it, expect } from 'vitest'
import { validNumber } from '../utils/formulaNumbers'
import { scenarioInput, newScenario } from './scenario'
it('drops hidden fields when switching back to one life and no illness', () => {
  const input = scenarioInput({
    ...newScenario(),
    basis: 'Single',
    secondAge: '40',
    secondSmoker: 'yes',
    lifeCover: '50000',
    lifeBand: 'A',
    illness: 'None',
    illnessCover: '1000',
  })
  expect(input.secondAge).toBeNull()
  expect(input.secondSmoker).toBeNull()
  expect(input.covers).toEqual([{ benefitCode: 'Life', coverBand: 'A', coverGbp: 50000 }])
})
it('keeps exact penny amounts and rejects silent decimal rounding', () => {
  expect(validNumber('0.00', 'money')).toBe(true)
  expect(validNumber('0.00', 'cover')).toBe(false)
  expect(validNumber('1.01', 'money')).toBe(true)
  expect(validNumber('80000000000000.01', 'money')).toBe(false)
  expect(validNumber('1.0000000000000001', 'factor')).toBe(false)
  expect(validNumber('1.125', 'factor')).toBe(true)
})
