import { screen } from '@testing-library/react'
import { it, expect, vi } from 'vitest'
import { ConfigurationFailure } from '../api/configurationRequest'
import { applicationClient } from '../api/applicationClient'
import { EvidenceCategory, WorkAction } from '../api/underwriting'
import { offered, work, setup, path } from '../test/underwritingFixture'

it('requires an explicit grant and hides internal data for scoped offer acceptance', async () => {
  expect(applicationClient(vi.fn(), true).underwriting).toBeUndefined()
  expect(applicationClient(vi.fn(), false, ['underwriting.manage']).underwriting).toBeUndefined()
  const { request, user, click } = setup(offered, false)
  await click('Record acceptance')
  expect(screen.queryByText(/Case owner/)).toBeNull()
  expect(screen.queryByText(/Referred/)).toBeNull()
  const confirm = screen.getByRole('button', { name: 'Confirm record acceptance' })
  expect(confirm).toBeDisabled()
  await user.click(screen.getByRole('checkbox', { name: /applicants/ }))
  request.mockResolvedValueOnce({ ...offered, accepted: true, canAccept: false })
  await user.click(confirm)
  expect(await screen.findByText(/Offer accepted/)).toBeVisible()
  expect(request).toHaveBeenLastCalledWith(
    path + 'accept',
    expect.any(AbortSignal),
    JSON.stringify({ consent: true, revision: 1, applicationRevision: 2 }),
  )
  expect(screen.queryByRole('button', { name: 'Record acceptance' })).toBeNull()
})
const journeyTimeoutMs = 20000
it(
  'records an evidence request and shows the returned reminder and due date',
  { timeout: journeyTimeoutMs },
  async () => {
    const { request, click, user } = setup()
    await click('Request evidence for life 1')
    await user.selectOptions(screen.getByLabelText(/Evidence category/), 'Medical report')
    await user.type(screen.getByLabelText(/Due date/), '2099-02-01')
    await user.type(screen.getByLabelText(/Reason/), 'Synthetic review')
    const item = {
      revision: 2,
      life: 1,
      category: EvidenceCategory.MedicalReport,
      dueDate: '2099-02-01',
      reason: 'Synthetic review',
      needsReview: false,
      reminders: 0,
    }
    request.mockResolvedValueOnce({ ...work, revision: 2, evidence: [item] })
    await click('Confirm request evidence')
    expect(await screen.findByText(/1 February 2099/)).toBeVisible()
    expect(screen.queryByRole('button', { name: 'Record decision for life 1' })).toBeNull()
    expect(request).toHaveBeenLastCalledWith(
      path + 'request',
      expect.any(AbortSignal),
      JSON.stringify({
        life: 1,
        reason: item.reason,
        category: item.category,
        dueDate: item.dueDate,
        revision: 1,
        applicationRevision: 2,
      }),
    )
    await click('Record reminder')
    await user.type(screen.getByLabelText(/Reason/), 'Sent')
    request.mockResolvedValueOnce({ ...work, revision: 3, evidence: [{ ...item, reminders: 1 }] })
    await click('Confirm record reminder')
    expect(await screen.findByText(/Reminders recorded 1/)).toBeVisible()
  },
)
it('shows a proposed decision only to a checker with approval authority', async () => {
  const proposal = { ...work.history[0], kind: WorkAction.PendingDecision, reason: 'Review rating' }
  const { click } = setup({
    ...work,
    history: [proposal],
    canApprove: true,
    canWork: false,
    lives: [{ ...work.lives[0], pendingApproval: 1, canApprove: true }],
  })
  await click('Approve decision for life 1')
  expect(screen.getByText('Review rating')).toBeVisible()
  expect(screen.getByRole('button', { name: 'Confirm approve decision' })).toBeDisabled()
})
it('does not offer approval for a life without independent authority', async () => {
  const proposal = { ...work.history[0], kind: WorkAction.PendingDecision, reason: 'Review rating' }
  setup({
    ...work,
    history: [proposal],
    canApprove: true,
    canWork: false,
    lives: [{ ...work.lives[0], pendingApproval: 1, canApprove: false }],
  })
  expect(await screen.findByText('Awaiting independent approval')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Approve decision for life 1' })).toBeNull()
})
it.each([403, 404, 409])(
  'clears protected information and releases the dialog after HTTP %i',
  async (status) => {
    const { request, click, lock } = setup({ ...work, canClaim: true })
    await click('Claim case')
    request.mockRejectedValueOnce(new ConfigurationFailure(status, 'Access changed'))
    await click('Confirm claim case')
    expect(await screen.findByRole('alert')).toBeVisible()
    expect(screen.queryByText(/Case owner/)).toBeNull()
    expect(lock).toHaveBeenLastCalledWith(false)
    expect(request).toHaveBeenCalledTimes(2)
  },
)
it('rejects unknown history codes before displaying internal content', async () => {
  setup({ ...work, history: [{ ...work.history[0], kind: 999 }] })
  expect(await screen.findByRole('alert')).toBeVisible()
  expect(screen.queryByText(/Case owner/)).toBeNull()
})
