import { record, version, date, text, type Version } from './products'
import { summary, type RateSummary } from './rates'
import { actions } from './approvalActions'
import type { Questionnaire, RuleSet } from './questionnaires'

export const commands = {
  approve: 'Approve',
  reject: 'Reject',
  refer: 'Refer',
  withdraw: 'Withdraw',
  resubmit: 'Resubmit',
} as const
export type Command = keyof typeof commands
export type Target = { kind: 'Product' | 'Rate'; versionId: string }
export type PublicationReview = {
  id: string
  status: string
  maker: string
  checker: string | null
  reason: string | null
  revision: number
  canApprove: boolean
  canReject: boolean
  canRefer: boolean
  canWithdraw: boolean
  canResubmit: boolean
}
export type Publication = Target &
  PublicationReview & {
    productVersionId: string
    effectiveFrom: string
    effectiveTo: string | null
    product: Version
    rate: RateSummary | null
  }
export type QuestionnairePublication = PublicationReview & {
  kind: 'Questionnaire'
  questionnaire: Questionnaire
  ruleVersion: RuleSet
}
export type Review =
  | Publication
  | QuestionnairePublication
  | import('./formulaPublicationClient').FormulaPublication
export function availableActions(row: Review) {
  const allowed: Record<Command, boolean> = {
    approve:
      row.status === 'Pending' &&
      row.canApprove &&
      (row.kind !== 'Rate' || row.product.status === 'Published'),
    reject: row.status === 'Pending' && row.canReject,
    refer: row.status === 'Pending' && row.canRefer,
    withdraw: (row.status === 'Pending' || row.status === 'Referred') && row.canWithdraw,
    resubmit: row.status === 'Referred' && row.canResubmit,
  }
  return actions.filter((action) => allowed[action])
}
function publication(value: unknown): value is Publication {
  if (!record(value) || !version(value.product) || value.productVersionId !== value.product.productVersionId)
    return false
  const valid =
    value.kind === 'Product'
      ? value.versionId === value.productVersionId && value.rate === null
      : value.kind === 'Rate' &&
        summary(value.rate) &&
        value.rate.productVersionId === value.productVersionId &&
        value.versionId === value.rate.rateVersionId
  const target = value.kind === 'Product' ? value.product : value.rate
  return (
    valid &&
    record(target) &&
    target.effectiveFrom === value.effectiveFrom &&
    target.effectiveTo === value.effectiveTo &&
    date(value.effectiveFrom) &&
    (value.effectiveTo === null || date(value.effectiveTo)) &&
    validReview(value)
  )
}
export function validReview(value: unknown): value is PublicationReview {
  return (
    record(value) &&
    text(value.id) &&
    text(value.status) &&
    text(value.maker) &&
    (value.checker === null || text(value.checker)) &&
    (value.reason === null || typeof value.reason === 'string') &&
    typeof value.revision === 'number' &&
    Number.isSafeInteger(value.revision) &&
    value.revision > 0 &&
    ['canApprove', 'canReject', 'canRefer', 'canWithdraw', 'canResubmit'].every(
      (key) => typeof value[key] === 'boolean',
    )
  )
}
export function publications(value: unknown): value is Publication[] {
  return (
    Array.isArray(value) &&
    value.every(publication) &&
    new Set(value.map((row) => row.id)).size === value.length
  )
}
