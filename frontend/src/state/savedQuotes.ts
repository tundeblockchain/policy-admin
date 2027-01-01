import type { Revision } from '../api/quoteHistory'
import type { Life, QuoteInput } from '../api/quotes'
import { blankLife, type LifeFields, type QuoteForm } from './quoteForm'

const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
const ukTime = new Intl.DateTimeFormat('en-GB', {
  dateStyle: 'long',
  timeStyle: 'short',
  timeZone: 'Europe/London',
})
export const pounds = (amount: number) => gbp.format(amount)
export const expiryTime = (date: Date) => ukTime.format(date)
export function customerReferences(input: QuoteInput) {
  return [input.firstLife, input.secondLife].flatMap((life) =>
    life && 'customerReference' in life && life.customerReference ? [life.customerReference] : [],
  )
}
function lifeFields(life: Life): LifeFields {
  const smoking = life.smoker ? 'yes' : 'no'
  if ('customerReference' in life && life.customerReference)
    return {
      birth: '',
      smoking,
      customer: { relatedReference: life.customerReference, displayName: 'Linked customer' },
    }
  return { smoking, birth: 'dateOfBirth' in life ? life.dateOfBirth : '' }
}
export function restoreForm(input: QuoteInput): QuoteForm {
  return {
    first: lifeFields(input.firstLife),
    second: input.secondLife ? lifeFields(input.secondLife) : blankLife,
    basis: input.secondLife ? 'Joint' : 'Single',
    start: input.proposedStartDate,
    frequency: input.frequency,
    term: String(input.termYears),
    cover: String(input.lifeCoverGbp),
    illness: input.criticalIllness ?? 'None',
    illnessCover: input.criticalIllnessGbp?.toString() ?? '',
  }
}

// A duplicate begins a new revision chain even though it retains a link to its source.
export function revisionHistory(row: Revision, rows: Revision[]) {
  const family = new Set([row.quote.reference])
  let current: Revision | undefined = row
  while (current && current.revision > 1) {
    const parent: string | null | undefined = current.parentReference
    if (!parent || family.has(parent)) break
    family.add(parent)
    current = rows.find((item) => item.quote.reference === parent)
  }
  const sorted = [...rows].sort((a, b) => a.revision - b.revision)
  for (const item of sorted) {
    if (item.revision > 1 && item.parentReference && family.has(item.parentReference))
      family.add(item.quote.reference)
  }
  return sorted.filter((item) => family.has(item.quote.reference))
}
