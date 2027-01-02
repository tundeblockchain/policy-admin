import { AssessmentOutcome } from '../api/disclosures'
import {
  CombinedDecision,
  EvidenceCategory,
  LoadingBenefit,
  LoadingKind,
  WorkAction,
} from '../api/underwriting'

export const decisions: Record<CombinedDecision, string> = {
  [CombinedDecision.Unresolved]: 'Further assessment required',
  [CombinedDecision.AwaitingUnderwriting]: 'Awaiting underwriting',
  [CombinedDecision.StandardOffer]: 'Standard terms',
  [CombinedDecision.RevisedOffer]: 'Revised terms',
  [CombinedDecision.Postponed]: 'Postponed',
  [CombinedDecision.Declined]: 'Declined',
}
export const outcomes: Record<AssessmentOutcome, string> = {
  [AssessmentOutcome.Standard]: 'Standard',
  [AssessmentOutcome.Rated]: 'Rated',
  [AssessmentOutcome.Excluded]: 'Excluded',
  [AssessmentOutcome.EvidenceRequired]: 'Evidence required',
  [AssessmentOutcome.Referred]: 'Referred',
  [AssessmentOutcome.Postponed]: 'Postponed',
  [AssessmentOutcome.Declined]: 'Declined',
}
export const categories: Record<EvidenceCategory, string> = {
  [EvidenceCategory.MedicalReport]: 'Medical report',
  [EvidenceCategory.Examination]: 'Examination results',
  [EvidenceCategory.Financial]: 'Financial evidence',
  [EvidenceCategory.Identity]: 'Identity document',
  [EvidenceCategory.Occupational]: 'Occupational questionnaire',
  [EvidenceCategory.Declaration]: 'Declaration',
}
export const actions: Record<WorkAction, string> = {
  [WorkAction.Claim]: 'Claim case',
  [WorkAction.Request]: 'Request evidence',
  [WorkAction.Receive]: 'Record receipt',
  [WorkAction.Decide]: 'Record decision',
  [WorkAction.Offer]: 'Create offer',
  [WorkAction.Accept]: 'Record acceptance',
  [WorkAction.Review]: 'Review request',
  [WorkAction.Approve]: 'Approve decision',
  [WorkAction.Remind]: 'Record reminder',
  [WorkAction.PendingDecision]: 'Proposed decision',
  [WorkAction.Reassign]: 'Reassign case',
  [WorkAction.Attach]: 'Attach evidence',
  [WorkAction.Renew]: 'Renew offer',
}
export const benefits: Record<LoadingBenefit, string> = {
  [LoadingBenefit.Life]: 'Life cover',
  [LoadingBenefit.Accelerated]: 'Accelerated critical illness',
  [LoadingBenefit.Additional]: 'Additional critical illness',
}
export const units: Record<LoadingKind, string> = {
  [LoadingKind.Percentage]: 'Percentage (%)',
  [LoadingKind.Fixed]: 'Fixed annual amount (£)',
  [LoadingKind.PerThousand]: 'Annual amount per £1,000 (£)',
}
export function options(names: Record<number, string>) {
  return Object.entries(names).map(([value, label]) => ({ value, label }))
}
export type Selection = { action: WorkAction; life?: number; relatedRevision?: number }
export type SelectWork = (choice: Selection) => void
