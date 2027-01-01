import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { pending, rate } from '../test/publicationFixture'
import { ConfigurationFailure } from '../api/configurationRequest'
import type { Publication } from '../api/publications'
import { reference } from '../utils/questionnaireReferences'

const button = (name: string) => screen.getByRole('button', { name })
function setup(row: Publication, permissions = ['approvals.fetch']) {
  const user = userEvent.setup()
  const list = vi.fn().mockResolvedValueOnce([row]).mockResolvedValue([])
  const decide = vi.fn().mockResolvedValue(undefined)
  render(
    <MemoryRouter initialEntries={['/approvals?queue=publications']}>
      <App
        session={{
          status: 'ready',
          signOut: vi.fn(),
          displayName: 'Reviewer',
          roles: [],
          brokerageId: null,
          permissions,
          publications: { list, decide, submit: vi.fn() },
          rateReview: { fetchPage: vi.fn(), exportRates: vi.fn() },
        }}
      />
    </MemoryRouter>,
  )
  return { user, list, decide }
}
it('does not fetch a restricted queue', () => {
  const { list } = setup(pending, [])
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(list).not.toHaveBeenCalled()
})
it('identifies the exact version, explains the impact, and refreshes after approval', async () => {
  const { user, list, decide } = setup(pending)
  expect(screen.getByRole('tab', { name: 'Publications' })).toHaveAttribute('aria-selected', 'true')
  const code = reference('PRD', pending.versionId)
  expect(await screen.findByText('Product version ' + code)).toBeVisible()
  await user.click(button('Approve'))
  expect(screen.getByRole('dialog')).toHaveTextContent(code)
  expect(screen.getByRole('dialog')).not.toHaveTextContent(pending.versionId)
  expect(screen.getByText(/Approval publishes this version from 1 January 2030/)).toBeVisible()
  await user.click(button('Confirm approval'))
  expect(decide).toHaveBeenCalledWith(
    { id: pending.id, action: 'approve', revision: 1, reason: null },
    expect.any(AbortSignal),
  )
  expect(await screen.findByText('Version published.')).toBeVisible()
  expect(await screen.findByText('No publication requests yet.')).toBeVisible()
  expect(list).toHaveBeenCalledTimes(2)
})
it('keeps the rejection reason after a stale decision', async () => {
  const { user, decide } = setup(pending)
  decide.mockRejectedValueOnce(new ConfigurationFailure(409, 'Publication conflict.'))
  await user.click(await screen.findByRole('button', { name: 'Reject' }))
  await user.click(button('Confirm rejection'))
  const reason = screen.getByRole('textbox', { name: /Reason/ })
  expect(reason).toHaveFocus()
  expect(decide).not.toHaveBeenCalled()
  await user.type(reason, 'Recheck')
  await user.click(button('Confirm rejection'))
  expect(await screen.findByText('Publication conflict.')).toBeVisible()
  expect(reason).toHaveValue('Recheck')
  expect(decide).toHaveBeenCalledOnce()
})
it('requires product publication before approving rates', async () => {
  setup({ ...pending, kind: 'Rate', rate, versionId: rate.rateVersionId, canApprove: false })
  expect(await screen.findByText(/Publish the product version before/)).toBeVisible()
  expect(screen.getByText('Rate version ' + reference('RAT', rate.rateVersionId))).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Review rates' })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Approve' })).toBeNull()
})
it('allows a maker to withdraw a referred publication', async () => {
  const { user, decide } = setup({ ...pending, status: 'Referred', canWithdraw: true, canResubmit: true })
  await user.click(await screen.findByRole('button', { name: 'Withdraw' }))
  await user.click(button('Confirm withdrawal'))
  expect(decide).toHaveBeenCalledWith(
    expect.objectContaining({ action: 'withdraw' }),
    expect.any(AbortSignal),
  )
})
it.each(['approvals.approve', 'rates.manage'])('permits rate review with %s', async (permission) => {
  setup({ ...pending, kind: 'Rate', rate, versionId: rate.rateVersionId }, ['approvals.fetch', permission])
  expect(await screen.findByRole('button', { name: 'Review rates' })).toBeVisible()
})
it.each([
  ['Refer', 'Confirm referral', 'refer'],
  ['Withdraw', 'Confirm withdrawal', 'withdraw'],
  ['Resubmit', 'Confirm resubmission', 'resubmit'],
])('supports %s when permitted', async (name, confirm, action) => {
  const { user, decide } = setup({
    ...pending,
    status: action === 'resubmit' ? 'Referred' : 'Pending',
    canApprove: false,
    canReject: false,
    canRefer: action === 'refer',
    canWithdraw: action === 'withdraw',
    canResubmit: action === 'resubmit',
  })
  await user.click(await screen.findByRole('button', { name }))
  await user.click(button(confirm))
  expect(decide).toHaveBeenCalledWith(expect.objectContaining({ action }), expect.any(AbortSignal))
})
