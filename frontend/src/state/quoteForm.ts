import { date } from '../api/products'
import type { QuoteInput, Life } from '../api/quotes'
import { validNumber } from '../utils/formulaNumbers'

export type CustomerSelection = { relatedReference: string; displayName: string }
export type LifeFields = { birth: string; smoking: string; customer?: CustomerSelection }
export const blankLife: LifeFields = { birth: '', smoking: '' }
export const blankQuote = {
  first: blankLife,
  second: blankLife,
  basis: '',
  start: '',
  frequency: '',
  term: '',
  cover: '',
  illness: 'None',
  illnessCover: '',
}
export type QuoteForm = typeof blankQuote

function lifeInput(life: LifeFields, kind: QuoteInput['kind']): Life | undefined {
  if (life.smoking !== 'no' && life.smoking !== 'yes') return
  const smoker = life.smoking === 'yes'
  // A full quote always takes the date of birth from the linked record on the server.
  if (kind === 'Full') return life.customer && { customerReference: life.customer.relatedReference, smoker }
  if (date(life.birth)) return { dateOfBirth: life.birth, smoker }
}

export function quoteInput(values: QuoteForm, kind: QuoteInput['kind']): QuoteInput | undefined {
  const { basis, start, term, frequency, cover, illness, illnessCover } = values
  const firstLife = lifeInput(values.first, kind)
  const secondLife = basis === 'Joint' ? lifeInput(values.second, kind) : undefined
  if (
    !firstLife ||
    !date(start) ||
    !validNumber(term, 'term') ||
    !validNumber(cover, 'cover') ||
    (frequency !== 'Monthly' && frequency !== 'Annual') ||
    (basis !== 'Single' && (basis !== 'Joint' || !secondLife)) ||
    (kind === 'Full' &&
      secondLife &&
      values.first.customer?.relatedReference === values.second.customer?.relatedReference)
  )
    return
  const input: QuoteInput = {
    kind,
    proposedStartDate: start,
    termYears: Number(term),
    frequency,
    firstLife,
    ...(secondLife ? { secondLife } : {}),
    lifeCoverGbp: Number(cover),
  }
  if (illness === 'None') return input
  if (
    (illness === 'CriticalIllnessAdditional' || illness === 'CriticalIllnessAccelerated') &&
    validNumber(illnessCover, 'cover')
  )
    return { ...input, criticalIllness: illness, criticalIllnessGbp: Number(illnessCover) }
}
