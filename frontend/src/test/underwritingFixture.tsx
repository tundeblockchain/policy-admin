import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import type { ConfigurationRequest } from '../api/configurationRequest'
import { applicationClient } from '../api/applicationClient'
import { UnderwritingWorkbench } from '../screens/UnderwritingWorkbench'
import { CombinedDecision, WorkAction } from '../api/underwriting'
import { AssessmentOutcome } from '../api/disclosures'

export const summary = {
  applicationReference: 'APP-000001',
  quoteReference: 'QUO-000001',
  expiresAt: '2099-05-01T00:00:00Z',
  proposedStartDate: '2099-05-01',
  annualGbp: 400,
  frequency: 'Annual' as const,
  customerReferences: ['CUS-000001'],
  termYears: 20,
  lifeCoverGbp: 200000,
}
export const work = {
  maximumBytes: 1024,
  canReassign: false,
  canRenew: false,
  terms: [],
  attachments: [],
  assignees: [],
  revision: 1,
  applicationRevision: 2,
  submitted: true,
  canManage: true,
  canClaim: false,
  canWork: true,
  canDecide: true,
  canApprove: false,
  canOffer: false,
  canAccept: false,
  accepted: false,
  assignedTo: 'Case owner',
  decision: CombinedDecision.AwaitingUnderwriting,
  annualGbp: null,
  expiresAt: null,
  lives: [{ life: 1, outcome: AssessmentOutcome.Referred, manualReview: true, pendingApproval: null }],
  evidence: [],
  history: [
    {
      revision: 1,
      kind: WorkAction.Claim,
      changedBy: 'Case owner',
      dateModified: '2030-01-01T12:00:00Z',
      loadings: [],
    },
  ],
}
export const offered = {
  ...work,
  canWork: false,
  canDecide: false,
  annualGbp: 425,
  expiresAt: '2099-05-01T00:00:00Z',
  canAccept: true,
}
export const path = 'applications/APP-000001/underwriting/'
export function setup(initial: unknown = work, medical = true, illness?: 'CriticalIllnessAdditional') {
  const request = vi.fn<ConfigurationRequest>().mockResolvedValueOnce(initial)
  const client = applicationClient(request, medical, ['underwriting.manage', 'offers.accept']).underwriting
  if (!client) throw new Error('Missing client')
  const lock = vi.fn()
  const user = userEvent.setup()
  render(<UnderwritingWorkbench client={client} summary={summary} illness={illness} lock={lock} />)
  const click = async (name: string) => user.click(await screen.findByRole('button', { name }))
  return { request, user, click, lock }
}
