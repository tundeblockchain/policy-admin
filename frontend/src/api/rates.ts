import { record, text, date } from './products'
type Life = { age: number; smoker: boolean }
type Key = {
  firstLife: Life
  secondLife: Life | null
  termYears: number
  benefitCode: string
  coverBand: string
}
export type RateError = { code: string; row: number | null; key: Key | null }
export type Result = { rateVersionId: string | null; rowCount: number; errors: RateError[] }
export type RateSummary = {
  rateVersionId: string
  productVersionId: string
  effectiveFrom: string
  effectiveTo: string | null
  status: string
  rowCount: number
}
export type Upload = { file: File; productVersionId: string; effectiveFrom: string; effectiveTo: string }
function life(x: unknown): x is Life {
  return record(x) && Number.isSafeInteger(x.age) && typeof x.smoker === 'boolean'
}
function rateKey(x: unknown): x is Key {
  return (
    record(x) &&
    life(x.firstLife) &&
    (x.secondLife === null || life(x.secondLife)) &&
    Number.isSafeInteger(x.termYears) &&
    text(x.benefitCode) &&
    text(x.coverBand)
  )
}
function error(x: unknown): x is RateError {
  return (
    record(x) &&
    text(x.code) &&
    (x.row === null || Number.isSafeInteger(x.row)) &&
    (x.key === null || rateKey(x.key))
  )
}
function count(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= 0
}
export function result(x: unknown, save: boolean): x is Result {
  if (!record(x) || !count(x.rowCount) || !Array.isArray(x.errors) || !x.errors.every(error)) return false
  if (x.errors.length > 0) return x.rateVersionId === null
  return x.rowCount > 0 && (save ? text(x.rateVersionId) : x.rateVersionId === null)
}
export function summary(x: unknown): x is RateSummary {
  return (
    record(x) &&
    text(x.rateVersionId) &&
    text(x.productVersionId) &&
    date(x.effectiveFrom) &&
    (x.effectiveTo === null || date(x.effectiveTo)) &&
    text(x.status) &&
    count(x.rowCount)
  )
}
