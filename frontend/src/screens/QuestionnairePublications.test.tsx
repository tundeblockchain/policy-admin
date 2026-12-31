import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { ConfigurationFailure } from '../api/configurationRequest'
import { questionnairePublicationClient } from '../api/questionnairePublicationClient'
import { pending } from '../test/questionnairePublicationFixture'
import { questionnaireReviewPath } from '../state/approvalQueues'

const grants = ['approvals.fetch', 'approvals.approve']
const button = (name: string) => screen.getByRole('button', { name })
function setup(permissions = grants, brokerageId: string | null = null, rows = [pending]) {
  const user = userEvent.setup()
  const request = vi.fn().mockResolvedValueOnce(rows)
  render(
    <MemoryRouter initialEntries={[questionnaireReviewPath]}>
      <App
        session={{
          status: 'ready',
          signOut: vi.fn(),
          displayName: 'Checker',
          roles: [],
          permissions,
          brokerageId,
          questionnairePublications: questionnairePublicationClient(request),
        }}
      />
    </MemoryRouter>,
  )
  return { user, request }
}

it.each([
  { permissions: ['approvals.fetch'], brokerageId: null },
  { permissions: ['products.manage'], brokerageId: null },
  { permissions: grants, brokerageId: 'broker' },
])('protects snapshots from $permissions with brokerage $brokerageId', ({ permissions, brokerageId }) => {
  const { request } = setup(permissions, brokerageId)
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(request).not.toHaveBeenCalled()
})
it('shows the submitted questions and rules and refreshes after independent approval', async () => {
  const { user, request } = setup()
  request.mockResolvedValueOnce(undefined).mockResolvedValueOnce([{ ...pending, status: 'Published' }])
  expect(screen.getByRole('tab', { name: 'Questionnaires' })).toHaveAttribute('aria-selected', 'true')
  expect(await screen.findByRole('article', { name: 'Travel planned' })).toHaveTextContent('Destination')
  expect(screen.getByText('Show when travel equals "Yes"')).toBeVisible()
  expect(screen.getByText('Check travel')).toBeVisible()
  await user.click(button('Approve'))
  expect(screen.getByRole('dialog')).toHaveTextContent(
    'Approval publishes these two saved versions together.',
  )
  await user.click(button('Confirm approval'))
  expect(request).toHaveBeenCalledWith(
    'questionnaire-publications/attempt/approve',
    expect.any(AbortSignal),
    JSON.stringify({ revision: 1, reason: null }),
  )
  expect(await screen.findByText('Published')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Approve' })).toBeNull()
})
it('shows the same compact references in the review card and decision dialog', async () => {
  const productVersionId = '12345678-1234-4000-8000-000000000001'
  const questionnaireVersionId = '22345678-1234-4000-8000-000000000002'
  const ruleVersionId = '32345678-1234-4000-8000-000000000003'
  const questionnaire = { ...pending.questionnaire, productVersionId, questionnaireVersionId }
  const ruleVersion = { ...pending.ruleVersion, questionnaireVersionId, ruleVersionId }
  const { user } = setup(grants, null, [{ ...pending, questionnaire, ruleVersion }])
  const card = await screen.findByRole('article')
  await user.click(button('Approve'))
  const dialog = screen.getByRole('dialog')
  for (const prefix of ['PRD', 'QST', 'RUL']) {
    const label = within(card).getByText(new RegExp(prefix + '-[A-Z0-9]+$'))
    expect(within(dialog).getByText(label.textContent ?? '')).toBeVisible()
  }
  for (const id of [productVersionId, questionnaireVersionId, ruleVersionId]) {
    expect(card).not.toHaveTextContent(id)
    expect(dialog).not.toHaveTextContent(id)
  }
})
it('explains default referral for an empty rule set without blocking other requests', async () => {
  const empty = { ...pending.ruleVersion, ruleVersionId: 'no-rules', rules: [] }
  setup(grants, null, [{ ...pending, id: 'another', ruleVersion: empty }, pending])
  expect(await screen.findByText('No rules configured. All cases refer for review.')).toBeVisible()
  expect(screen.getByText('Check travel')).toBeVisible()
})
it('keeps rejection notes when another reviewer has already acted', async () => {
  const { user, request } = setup()
  request.mockRejectedValueOnce(new ConfigurationFailure(409, 'Conflict'))
  await user.click(await screen.findByRole('button', { name: 'Reject' }))
  await user.click(button('Confirm rejection'))
  const reason = screen.getByRole('textbox', { name: /Reason/ })
  expect(reason).toHaveFocus()
  expect(request).toHaveBeenCalledOnce()
  await user.type(reason, 'Recheck')
  await user.click(button('Confirm rejection'))
  expect(await screen.findByText(/Refresh the questionnaire approvals/)).toBeVisible()
  expect(reason).toHaveValue('Recheck')
})
it('lets the maker resubmit a referred pair but never self-approve', async () => {
  const { user, request } = setup(['approvals.fetch', 'products.manage', 'approvals.submit'])
  request
    .mockResolvedValueOnce([{ ...pending, status: 'Referred', canResubmit: true }])
    .mockResolvedValueOnce(undefined)
    .mockResolvedValueOnce([
      { ...pending, canApprove: false, canReject: false, canRefer: false, canWithdraw: true },
    ])
  await screen.findByText('Pending')
  await user.click(button('Refresh'))
  await user.click(await screen.findByRole('button', { name: 'Resubmit' }))
  await user.click(button('Confirm resubmission'))
  expect(await screen.findByRole('button', { name: 'Withdraw' })).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Approve' })).toBeNull()
})
