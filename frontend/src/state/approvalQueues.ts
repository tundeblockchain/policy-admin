import type { Session } from './session'

export const mergeReviewPath = '/approvals?queue=merges'

export function permittedQueues(session: Extract<Session, { status: 'ready' }>) {
  const { brokerageId, permissions, approvals, merges } = session
  if (brokerageId !== null) return
  const requests = permissions.includes('approvals.fetch') ? approvals : undefined
  const reviews =
    permissions.includes('customers.fetch') && permissions.includes('customers.approve') && merges?.decide
      ? merges
      : undefined
  const publications = permissions.includes('approvals.fetch') ? session.publications : undefined
  const rateReview =
    publications && (permissions.includes('rates.manage') || permissions.includes('approvals.approve'))
      ? session.rateReview
      : undefined
  if (requests || reviews || publications) return { requests, reviews, publications, rateReview }
}

export type ApprovalQueues = NonNullable<ReturnType<typeof permittedQueues>>
