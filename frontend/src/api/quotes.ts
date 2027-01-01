import { record, text } from './products'
import { amount, benefit, type Benefit } from './formulas'

export type Life = { smoker: boolean } & ({ dateOfBirth: string } | { customerReference: string })
export type QuoteInput = {
  kind: 'Quick' | 'Full'
  proposedStartDate: string
  firstLife: Life
  secondLife?: Life
  frequency: 'Annual' | 'Monthly'
  termYears: number
  lifeCoverGbp: number
  criticalIllness?: Exclude<Benefit, 'Life'>
  criticalIllnessGbp?: number
}
type Line = {
  benefitCode: Benefit
  coverBand: string
  coverGbp: number
  annualRate: string
  baseGbp: number
  medicalLoadingGbp: number
  occupationalLoadingGbp: number
  feeGbp: number
  minimumAdjustmentGbp: number
  totalGbp: number
}
export type Breakdown = { policyFeeGbp: number; policyMinimumAdjustmentGbp: number; benefits: Line[] }
export type Quote = {
  reference: string
  annualGbp: number
  regularInstalmentGbp: number
  lastInstalmentGbp: number
  breakdown?: Breakdown
}

function validLine(row: unknown): row is Line {
  return (
    record(row) &&
    benefit(row.benefitCode) &&
    text(row.coverBand) &&
    text(row.annualRate) &&
    /^\d+(\.\d+)?$/.test(row.annualRate) &&
    [
      'coverGbp',
      'baseGbp',
      'medicalLoadingGbp',
      'occupationalLoadingGbp',
      'feeGbp',
      'minimumAdjustmentGbp',
      'totalGbp',
    ].every((key) => amount(row[key]))
  )
}
function validBreakdown(row: unknown): row is Breakdown {
  if (
    !record(row) ||
    !amount(row.policyFeeGbp) ||
    !amount(row.policyMinimumAdjustmentGbp) ||
    !Array.isArray(row.benefits) ||
    !row.benefits.every(validLine)
  )
    return false
  const keys = new Set(row.benefits.map((b) => b.benefitCode))
  return keys.size === row.benefits.length && keys.has('Life')
}
export function validQuote(row: unknown): row is Quote {
  return (
    record(row) &&
    text(row.reference) &&
    /^QUO-\d+$/.test(row.reference) &&
    amount(row.annualGbp) &&
    amount(row.regularInstalmentGbp) &&
    amount(row.lastInstalmentGbp) &&
    (row.breakdown === undefined || validBreakdown(row.breakdown))
  )
}
