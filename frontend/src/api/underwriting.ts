import type { AssessmentOutcome } from './disclosures'

// Stable API codes. Operation names map to lower-case route segments only in the client.
export enum WorkAction {
  Claim = 1,
  Request = 2,
  Receive = 3,
  Decide = 4,
  Offer = 5,
  Accept = 6,
  Review = 7,
  Approve = 8,
  Remind = 9,
  PendingDecision = 10,
  Reassign = 11,
  Attach = 12,
  Renew = 13,
}
export enum TermKind {
  Exclusion = 1,
  Remove = 2,
}
export type Term = { life: number; benefit: LoadingBenefit; kind: TermKind; reason: string }
export type EvidenceAttachment = {
  revision: number
  relatedRevision: number
  fileName: string
  mediaType: string
}
export enum CombinedDecision {
  Unresolved = 1,
  AwaitingUnderwriting = 2,
  StandardOffer = 3,
  RevisedOffer = 4,
  Postponed = 5,
  Declined = 6,
}
export enum EvidenceCategory {
  MedicalReport = 1,
  Examination = 2,
  Financial = 3,
  Identity = 4,
  Occupational = 5,
  Declaration = 6,
}
export enum LoadingBenefit {
  Life = 1,
  Accelerated = 2,
  Additional = 3,
}
export enum LoadingKind {
  Percentage = 1,
  Fixed = 2,
  PerThousand = 3,
}

export type Loading = { life: number; benefit: LoadingBenefit; kind: LoadingKind; amount: number }
export type ActionInput = {
  life?: number
  relatedRevision?: number
  category?: EvidenceCategory
  dueDate?: string
  outcome?: AssessmentOutcome
  reason?: string
  consent?: boolean
  loadings?: Loading[]
  terms?: Term[]
  assigneeUid?: string
  file?: File
}
export type WorkLife = {
  canApprove?: boolean
  life: number
  outcome: AssessmentOutcome
  manualReview: boolean
  pendingApproval: number | null
}
export type Evidence = {
  revision: number
  life: number
  category: EvidenceCategory
  dueDate: string
  reason: string
  needsReview: boolean
  reminders: number
}
export type WorkHistory = {
  revision: number
  kind: WorkAction
  life?: number | null
  relatedRevision?: number | null
  reason?: string | null
  changedBy: string
  dateModified: string
  outcome?: AssessmentOutcome | null
  loadings: Loading[]
  terms?: Term[] | null
  assignee?: string | null
}
export type WorkSummary = {
  revision: number
  applicationRevision: number
  submitted: boolean
  canManage: boolean
  canClaim: boolean
  canWork: boolean
  canDecide: boolean
  canApprove: boolean
  canOffer: boolean
  canAccept: boolean
  accepted: boolean
  assignedTo: string | null
  decision: CombinedDecision | null
  annualGbp: number | null
  expiresAt: string | null
  lives: WorkLife[]
  evidence: Evidence[]
  history: WorkHistory[]
  maximumBytes: number
  canRenew: boolean
  canReassign: boolean
  assignees: { uid: string; displayName: string }[]
  terms: Term[]
  attachments: EvidenceAttachment[]
}
