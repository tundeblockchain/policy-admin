import { record, text } from './products'

export type RateFilters = {
  age: string
  smoker: string
  termYears: string
  benefitCode: string
  coverBand: string
}
export const emptyFilters: RateFilters = {
  age: '',
  smoker: '',
  termYears: '',
  benefitCode: '',
  coverBand: '',
}
export type RateComparison = {
  firstAge: number
  firstSmoker: boolean
  secondAge: number | null
  secondSmoker: boolean | null
  termYears: number
  benefitCode: string
  coverBand: string
  annualRate: string
  previousRate: string | null
  percentageChange: string | null
}
export type RatePage = {
  page: number
  pageSize: number
  totalCount: number
  rateVersionId: string
  previousRateVersionId: string | null
  items: RateComparison[]
}
function natural(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= 0
}
function decimal(value: unknown): value is string {
  return typeof value === 'string' && /^\d+(?:\.\d+)?$/.test(value)
}
export function zero(value: string) {
  return /^-?0+(?:\.0+)?$/.test(value)
}
function comparison(value: unknown): value is RateComparison {
  if (!record(value)) return false
  const single = value.secondAge === null && value.secondSmoker === null
  const joint = natural(value.secondAge) && typeof value.secondSmoker === 'boolean'
  if (value.previousRate !== null && !decimal(value.previousRate)) return false
  const comparable = value.previousRate !== null && !zero(value.previousRate)
  return (
    natural(value.firstAge) &&
    typeof value.firstSmoker === 'boolean' &&
    (single || joint) &&
    natural(value.termYears) &&
    value.termYears > 0 &&
    text(value.benefitCode) &&
    text(value.coverBand) &&
    decimal(value.annualRate) &&
    (comparable
      ? text(value.percentageChange) && /^-?\d+(?:\.\d+)?$/.test(value.percentageChange)
      : value.percentageChange === null)
  )
}
export function validPage(value: unknown, rateVersionId: string, page: number): value is RatePage {
  if (
    !record(value) ||
    value.rateVersionId !== rateVersionId ||
    value.page !== page ||
    !natural(value.pageSize) ||
    !value.pageSize ||
    !natural(value.totalCount) ||
    !(value.previousRateVersionId === null || text(value.previousRateVersionId)) ||
    !Array.isArray(value.items) ||
    !value.items.every(comparison)
  )
    return false
  const remaining = Math.max(0, value.totalCount - (page - 1) * value.pageSize)
  return (
    value.items.length === Math.min(remaining, value.pageSize) &&
    (value.previousRateVersionId !== null || value.items.every((row) => row.previousRate === null))
  )
}
