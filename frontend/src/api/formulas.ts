import { record, text, date } from './products'
export const benefitNames = {
  Life: 'Life cover',
  CriticalIllnessAccelerated: 'Accelerated critical illness',
  CriticalIllnessAdditional: 'Additional critical illness',
}
export type Benefit = keyof typeof benefitNames
export type Term = {
  benefitCode: Benefit
  rateMultiplier: number
  medicalLoadingPercent: number
  occupationalLoadingPercent: number
  annualFeeGbp: number
  minimumAnnualGbp: number
}
export type FormulaInput = {
  productVersionId: string
  rounding: 'AwayFromZero' | 'ToEven'
  policyFeeGbp: number
  minimumAnnualGbp: number
  benefits: Term[]
}
type Audit = { changedBy: string; dateModified: string }
export type Formula = FormulaInput & Audit & { formulaVersionId: string }
export type Pair = {
  productVersionId: string
  currentFormulaVersionId: string
  currentRateVersionId: string
  proposedFormulaVersionId: string
  proposedRateVersionId: string
}
export type Batch = Pair & Audit & { batchId: string }
export type Cover = { benefitCode: Benefit; coverBand: string; coverGbp: number }
export type Scenario = {
  proposedStartDate: string
  firstAge: number
  firstSmoker: boolean
  secondAge: number | null
  secondSmoker: boolean | null
  termYears: number
  frequency: 'Annual' | 'Monthly'
}
export type BatchInput = Pair & { scenarios: (Scenario & { covers: Cover[] })[] }

export function amount(x: unknown): x is number {
  return typeof x === 'number' && Number.isFinite(x) && x >= 0
}
export function benefit(x: unknown): x is Benefit {
  return text(x) && Object.hasOwn(benefitNames, x)
}
function term(x: unknown): x is Term {
  return (
    record(x) &&
    benefit(x.benefitCode) &&
    amount(x.rateMultiplier) &&
    x.rateMultiplier > 0 &&
    amount(x.medicalLoadingPercent) &&
    amount(x.occupationalLoadingPercent) &&
    amount(x.annualFeeGbp) &&
    amount(x.minimumAnnualGbp)
  )
}
export function settings(x: unknown, id: string): x is FormulaInput {
  if (
    !record(x) ||
    x.productVersionId !== id ||
    !amount(x.policyFeeGbp) ||
    !amount(x.minimumAnnualGbp) ||
    (x.rounding !== 'AwayFromZero' && x.rounding !== 'ToEven') ||
    !Array.isArray(x.benefits) ||
    !x.benefits.every(term)
  )
    return false
  const keys = new Set(x.benefits.map((b) => b.benefitCode))
  return keys.has('Life') && keys.size === x.benefits.length
}
function audit(x: unknown): x is Audit {
  return record(x) && text(x.changedBy) && text(x.dateModified) && Number.isFinite(Date.parse(x.dateModified))
}
export function formula(x: unknown, id: string): x is Formula {
  return record(x) && text(x.formulaVersionId) && audit(x) && settings(x, id)
}
export function batch(x: unknown, id: string): x is Batch {
  return (
    record(x) &&
    x.productVersionId === id &&
    text(x.batchId) &&
    text(x.currentFormulaVersionId) &&
    text(x.currentRateVersionId) &&
    text(x.proposedFormulaVersionId) &&
    text(x.proposedRateVersionId) &&
    audit(x)
  )
}
export function scenario(x: unknown): x is Scenario & { scenarioId: string } {
  return (
    record(x) &&
    text(x.scenarioId) &&
    date(x.proposedStartDate) &&
    Number.isSafeInteger(x.firstAge) &&
    typeof x.firstSmoker === 'boolean' &&
    ((x.secondAge === null && x.secondSmoker === null) ||
      (Number.isSafeInteger(x.secondAge) && typeof x.secondSmoker === 'boolean')) &&
    Number.isSafeInteger(x.termYears) &&
    (x.frequency === 'Annual' || x.frequency === 'Monthly')
  )
}
