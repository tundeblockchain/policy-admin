import { record, text } from './products'
import {
  amount,
  benefit,
  batch,
  scenario,
  type Batch,
  type Cover,
  type Benefit,
  type Scenario,
} from './formulas'
type Id = { scenarioId: string }
type Side = Id & { isProposed: boolean }
type Charge = Side & {
  benefitCode: Benefit
  annualRate: string
  baseGbp: number
  medicalLoadingGbp: number
  occupationalLoadingGbp: number
  feeGbp: number
  minimumAdjustmentGbp: number
  totalGbp: number
}
type Amounts<T> = {
  policyMinimumAdjustmentGbp: T
  annualGbp: T
  regularInstalmentGbp: T
  lastInstalmentGbp: T
}
type Outcome = Side & (({ failureCode: null } & Amounts<number>) | ({ failureCode: string } & Amounts<null>))
export type Detail = {
  batch: Batch
  scenarios: (Scenario & Id)[]
  covers: (Cover & Id)[]
  results: Outcome[]
  benefits: Charge[]
}
export function groupScenarios<T extends Id>(items: T[]) {
  const groups = new Map<string, T[]>()
  for (const item of items) {
    const group = groups.get(item.scenarioId)
    if (group) group.push(item)
    else groups.set(item.scenarioId, [item])
  }
  return (id: string) => groups.get(id) ?? []
}
function side(x: unknown): x is Side & Record<string, unknown> {
  return record(x) && text(x.scenarioId) && typeof x.isProposed === 'boolean'
}
function charge(x: unknown): x is Charge {
  return (
    record(x) &&
    side(x) &&
    benefit(x.benefitCode) &&
    text(x.annualRate) &&
    /^\d+(?:\.\d+)?$/.test(x.annualRate) &&
    amount(x.baseGbp) &&
    amount(x.medicalLoadingGbp) &&
    amount(x.occupationalLoadingGbp) &&
    amount(x.feeGbp) &&
    amount(x.minimumAdjustmentGbp) &&
    amount(x.totalGbp)
  )
}
function outcome(x: unknown): x is Outcome {
  if (!record(x) || !side(x)) return false
  const values = [x.policyMinimumAdjustmentGbp, x.annualGbp, x.regularInstalmentGbp, x.lastInstalmentGbp]
  return x.failureCode === null
    ? values.every(amount)
    : text(x.failureCode) && values.every((v) => v === null)
}
function cover(x: unknown): x is Cover & Id {
  return record(x) && text(x.scenarioId) && benefit(x.benefitCode) && text(x.coverBand) && amount(x.coverGbp)
}
export function detail(x: unknown, id: string): x is Detail {
  if (
    !record(x) ||
    !batch(x.batch, id) ||
    !Array.isArray(x.scenarios) ||
    !x.scenarios.length ||
    !x.scenarios.every(scenario) ||
    !Array.isArray(x.covers) ||
    !x.covers.every(cover) ||
    !Array.isArray(x.benefits) ||
    !x.benefits.every(charge) ||
    !Array.isArray(x.results) ||
    !x.results.every(outcome)
  )
    return false
  const { scenarios, covers, benefits, results } = x
  const ids = new Set(scenarios.map((s) => s.scenarioId))
  if (
    ids.size !== scenarios.length ||
    ![...covers, ...benefits, ...results].every((row) => ids.has(row.scenarioId))
  )
    return false
  const getCovers = groupScenarios(covers),
    getResults = groupScenarios(results),
    getBenefits = groupScenarios(benefits)
  return scenarios.every((s) => {
    const codes = getCovers(s.scenarioId).map((c) => c.benefitCode)
    if (!codes.includes('Life') || new Set(codes).size !== codes.length) return false
    return [true, false].every((proposed) => {
      const pick = (row: Side) => row.isProposed === proposed
      const rows = getResults(s.scenarioId).filter(pick)
      const lines = getBenefits(s.scenarioId).filter(pick)
      return (
        rows.length === 1 &&
        (rows[0].failureCode !== null
          ? lines.length === 0
          : lines.length === codes.length &&
            codes.every((code) => lines.some((line) => line.benefitCode === code)))
      )
    })
  })
}
