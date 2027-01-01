import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import { date, record, text } from './products'
import { amount, benefit, type Formula, type Term } from './formulas'
import { validReview, type PublicationReview } from './publications'
import type { Decision } from './publicationClient'

const path = 'formula-publications'
const statuses = ['Pending', 'Referred', 'Rejected', 'Withdrawn', 'Published']
export type FormulaSubmission = {
  formulaVersionId: string
  effectiveFrom: string
  effectiveTo: string | null
}
export type FormulaPublication = PublicationReview &
  Omit<FormulaSubmission, 'formulaVersionId'> & {
    kind: 'Formula'
    productVersionId: string
    versionId: string
    formula: ReviewFormula
  }

type Factors = 'rateMultiplier' | 'medicalLoadingPercent' | 'occupationalLoadingPercent'
type ReviewTerm = Omit<Term, Factors> & Record<Factors, string>
export type ReviewFormula = Omit<Formula, 'benefits'> & { benefits: ReviewTerm[] }

// Review values are decimal strings. Converting them to Number can hide differences between versions.
function decimal(value: unknown): value is string {
  return text(value) && /^\d+(\.\d+)?$/.test(value)
}
function validTerm(row: unknown): row is ReviewTerm {
  return (
    record(row) &&
    benefit(row.benefitCode) &&
    decimal(row.rateMultiplier) &&
    /[1-9]/.test(row.rateMultiplier) &&
    decimal(row.medicalLoadingPercent) &&
    decimal(row.occupationalLoadingPercent) &&
    amount(row.annualFeeGbp) &&
    amount(row.minimumAnnualGbp)
  )
}
function formula(row: unknown, product: string): row is ReviewFormula {
  if (
    !record(row) ||
    row.productVersionId !== product ||
    !text(row.formulaVersionId) ||
    !text(row.changedBy) ||
    !text(row.dateModified) ||
    !Number.isFinite(Date.parse(row.dateModified)) ||
    !amount(row.policyFeeGbp) ||
    !amount(row.minimumAnnualGbp) ||
    (row.rounding !== 'ToEven' && row.rounding !== 'AwayFromZero') ||
    !Array.isArray(row.benefits) ||
    !row.benefits.every(validTerm)
  )
    return false
  const codes = new Set(row.benefits.map((item) => item.benefitCode))
  return codes.has('Life') && codes.size === row.benefits.length
}

function validFormula(value: unknown): value is FormulaPublication {
  return (
    record(value) &&
    value.kind === 'Formula' &&
    text(value.status) &&
    statuses.includes(value.status) &&
    date(value.effectiveFrom) &&
    (value.effectiveTo === null || (date(value.effectiveTo) && value.effectiveTo > value.effectiveFrom)) &&
    text(value.productVersionId) &&
    formula(value.formula, value.productVersionId) &&
    value.formula.formulaVersionId === value.versionId &&
    validReview(value)
  )
}

export function formulaPublicationClient(request: ConfigurationRequest) {
  async function write(route: string, body: unknown, signal: AbortSignal) {
    try {
      const result = await request(route, signal, JSON.stringify(body))
      if (result !== undefined) throw new Error('Invalid acknowledgement')
    } catch (error) {
      if (error instanceof ConfigurationFailure && error.status === 409)
        throw new ConfigurationFailure(
          409,
          'Refresh and check the product, publication dates and successful simulation before trying again.',
        )
      throw error
    }
  }
  return {
    async list(this: void, signal: AbortSignal) {
      const rows = await request(path, signal)
      if (
        !Array.isArray(rows) ||
        !rows.every(validFormula) ||
        new Set(rows.map((r) => r.id)).size !== rows.length
      )
        throw new Error('Invalid formula publication history')
      return rows
    },
    async evidence(this: void, signal: AbortSignal) {
      const ids = await request(path + '/evidence', signal)
      if (!Array.isArray(ids) || !ids.every(text)) throw new Error('Invalid simulation evidence')
      return new Set(ids)
    },
    submit(input: FormulaSubmission, signal: AbortSignal) {
      return write(path, input, signal)
    },
    decide({ id, action, revision, reason }: Decision, signal: AbortSignal) {
      return write(path + '/' + encodeURIComponent(id) + '/' + action, { revision, reason }, signal)
    },
  }
}
export type FormulaPublicationClient = ReturnType<typeof formulaPublicationClient>
