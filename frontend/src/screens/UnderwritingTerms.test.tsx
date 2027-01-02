import { screen } from '@testing-library/react'
import { it, expect } from 'vitest'
import { work, offered, path, setup } from '../test/underwritingFixture'
import { LoadingBenefit, TermKind } from '../api/underwriting'
import { AssessmentOutcome } from '../api/disclosures'

const lifeTerm = {
  life: 1,
  benefit: LoadingBenefit.Life,
  kind: TermKind.Exclusion,
  reason: 'Example exclusion',
}
const removal = { life: 1, benefit: LoadingBenefit.Additional, kind: TermKind.Remove, reason: 'Remove CI' }
const timeout = 20000
it(
  'submits separate exclusions and optional CI removal without allowing life cover removal',
  { timeout },
  async () => {
    const { user, request, click } = setup(work, true, 'CriticalIllnessAdditional')
    await click('Record decision for life 1')
    await user.selectOptions(screen.getByLabelText(/^Decision/), 'Excluded')
    expect(screen.getAllByRole('option', { name: 'Remove cover for all lives' })).toHaveLength(1)
    await user.selectOptions(screen.getByLabelText('Life cover terms'), 'Specific exclusion')
    await user.type(screen.getByLabelText(/Life cover wording/), lifeTerm.reason)
    await user.selectOptions(
      screen.getByLabelText('Additional critical illness terms'),
      'Remove cover for all lives',
    )
    await user.type(screen.getByLabelText(/Additional critical illness wording/), removal.reason)
    await user.type(screen.getByLabelText(/Reason/), 'Test')
    request.mockResolvedValueOnce({ ...work, revision: 2 })
    await click('Confirm record decision')
    expect(request).toHaveBeenLastCalledWith(
      path + 'decide',
      expect.any(AbortSignal),
      JSON.stringify({
        life: 1,
        reason: 'Test',
        outcome: AssessmentOutcome.Excluded,
        terms: [lifeTerm, removal],
        revision: 1,
        applicationRevision: 2,
      }),
    )
  },
)
it('shows presented wording to an accepting broker while keeping internal reasons hidden', async () => {
  setup(
    { ...offered, terms: [lifeTerm, removal], history: [{ ...work.history[0], reason: 'Internal' }] },
    false,
  )
  expect(await screen.findByText(/Removed for all lives/)).toBeVisible()
  expect(screen.getByText(/Example exclusion/)).toBeVisible()
  expect(screen.queryByText('Internal')).toBeNull()
})
it('fails closed on an unexpected removal of mandatory life cover', async () => {
  setup({ ...offered, terms: [{ ...lifeTerm, kind: TermKind.Remove }] }, false)
  expect(await screen.findByRole('alert')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Record acceptance' })).toBeNull()
})
it('requires a renewal reason and fresh consent for unchanged terms', { timeout }, async () => {
  const { user, click, request } = setup({ ...offered, canRenew: true, canAccept: false })
  await click('Renew offer')
  expect(screen.getByRole('button', { name: 'Confirm renew offer' })).toBeDisabled()
  await user.type(screen.getByLabelText(/Reason/), 'Unchanged')
  request.mockResolvedValueOnce({ ...offered, revision: 2 })
  await click('Confirm renew offer')
  expect(request).toHaveBeenLastCalledWith(
    path + 'renew',
    expect.any(AbortSignal),
    JSON.stringify({ reason: 'Unchanged', revision: 1, applicationRevision: 2 }),
  )
  await click('Record acceptance')
  expect(screen.getByRole('checkbox')).not.toBeChecked()
})
it('submits the eligible underwriter identifier without rendering it', { timeout }, async () => {
  const { user, click, request } = setup({
    ...work,
    canReassign: true,
    assignees: [{ uid: 'staff-test', displayName: 'Case reviewer' }],
  })
  await click('Reassign case')
  await user.selectOptions(screen.getByLabelText(/Underwriter/), 'Case reviewer')
  expect(screen.queryByText('staff-test')).toBeNull()
  await user.type(screen.getByLabelText(/Reason/), 'Cover')
  request.mockResolvedValueOnce({ ...work, revision: 2, canWork: false, assignedTo: 'Case reviewer' })
  await click('Confirm reassign case')
  expect(await screen.findByText(/Assigned to Case reviewer/)).toBeVisible()
  expect(request).toHaveBeenLastCalledWith(
    path + 'reassign',
    expect.any(AbortSignal),
    JSON.stringify({ assigneeUid: 'staff-test', reason: 'Cover', revision: 1, applicationRevision: 2 }),
  )
})
