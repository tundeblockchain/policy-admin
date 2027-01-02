import { record, text } from './products'
import { validDetails, validTerms } from './underwritingDetails'
import { AssessmentOutcome } from './disclosures'
import {
  WorkAction,
  CombinedDecision,
  EvidenceCategory,
  LoadingKind,
  LoadingBenefit,
  type WorkSummary,
  type WorkLife,
  type Loading,
  type WorkHistory,
  type Evidence,
} from './underwriting'

function code(value: unknown, values: object) {
  return typeof value === 'number' && Object.values(values).includes(value)
}
function count(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= 0
}
function positive(value: unknown): value is number {
  return count(value) && value > 0
}
function validLife(value: unknown, size: number) {
  return positive(value) && value <= size
}
function time(value: unknown) {
  return text(value) && Number.isFinite(Date.parse(value))
}
function life(x: unknown, size: number): x is WorkLife {
  return (
    record(x) &&
    validLife(x.life, size) &&
    code(x.outcome, AssessmentOutcome) &&
    typeof x.manualReview === 'boolean' &&
    (x.canApprove === undefined || typeof x.canApprove === 'boolean') &&
    (x.pendingApproval === null || positive(x.pendingApproval))
  )
}
function evidence(x: unknown, size: number): x is Evidence {
  return (
    record(x) &&
    positive(x.revision) &&
    validLife(x.life, size) &&
    code(x.category, EvidenceCategory) &&
    time(x.dueDate) &&
    text(x.reason) &&
    typeof x.needsReview === 'boolean' &&
    count(x.reminders)
  )
}
function loading(x: unknown, size: number): x is Loading {
  return (
    record(x) &&
    validLife(x.life, size) &&
    code(x.benefit, LoadingBenefit) &&
    code(x.kind, LoadingKind) &&
    typeof x.amount === 'number' &&
    Number.isFinite(x.amount) &&
    x.amount > 0
  )
}
function history(x: unknown, size: number): x is WorkHistory {
  return (
    record(x) &&
    positive(x.revision) &&
    code(x.kind, WorkAction) &&
    (x.life == null || validLife(x.life, size)) &&
    (x.relatedRevision == null || positive(x.relatedRevision)) &&
    (x.reason == null || text(x.reason)) &&
    (x.assignee == null || text(x.assignee)) &&
    (x.terms == null || validTerms(x.terms, size)) &&
    text(x.changedBy) &&
    time(x.dateModified) &&
    (x.outcome == null || code(x.outcome, AssessmentOutcome)) &&
    Array.isArray(x.loadings) &&
    x.loadings.every((item: unknown) => loading(item, size))
  )
}
function valid(value: unknown, size: number): value is WorkSummary {
  return (
    record(value) &&
    count(value.revision) &&
    count(value.applicationRevision) &&
    validDetails(value, size) &&
    [
      'submitted',
      'canManage',
      'canClaim',
      'canWork',
      'canDecide',
      'canApprove',
      'canOffer',
      'canAccept',
      'accepted',
    ].every((k) => typeof value[k] === 'boolean') &&
    (value.assignedTo === null || text(value.assignedTo)) &&
    (value.decision === null || code(value.decision, CombinedDecision)) &&
    (value.annualGbp === null ||
      (typeof value.annualGbp === 'number' && Number.isFinite(value.annualGbp) && value.annualGbp >= 0)) &&
    (value.expiresAt === null || time(value.expiresAt)) &&
    Array.isArray(value.lives) &&
    value.lives.every((x: unknown) => life(x, size)) &&
    Array.isArray(value.evidence) &&
    value.evidence.every((x: unknown) => evidence(x, size)) &&
    Array.isArray(value.history) &&
    value.history.every((x: unknown) => history(x, size))
  )
}

export function readWork(value: unknown, size: number, manage: boolean, accept: boolean): WorkSummary {
  if (!valid(value, size)) throw new Error('Invalid underwriting response')
  if ((value.canAccept || value.accepted) && (value.annualGbp === null || !value.expiresAt))
    throw new Error('Missing terms')
  const canAccept = accept && value.canAccept && !value.accepted
  if (manage && value.canManage) return { ...value, canAccept }
  // A changed grant must drop all internal information, even if an unexpected response includes it.
  return {
    ...value,
    canAccept,
    canManage: false,
    canClaim: false,
    canWork: false,
    canDecide: false,
    canApprove: false,
    canOffer: false,
    lives: [],
    evidence: [],
    history: [],
    decision: null,
    assignedTo: null,
    canRenew: false,
    canReassign: false,
    attachments: [],
    assignees: [],
    terms: value.expiresAt ? value.terms : [],
    annualGbp: value.expiresAt ? value.annualGbp : null,
  }
}
