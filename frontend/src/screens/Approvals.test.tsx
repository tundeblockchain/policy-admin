import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { ApprovalFailure } from '../api/approvalClient'
import type { Approval } from '../api/approvals'

const row: Approval = {
  id: 'sample',
  transaction: 'ClaimPayment',
  description: 'Sample claim',
  maker: 'Maker',
  checker: null,
  status: 'Pending',
  amount: 500,
  canApprove: true,
}
function setup(permissions: string[], rows: Approval[] = [], brokerageId: string | null = null) {
  const user = userEvent.setup()
  const approvals = {
    recheck: vi.fn(),
    list: vi.fn().mockResolvedValue({ rows, maximum: 500 }),
    submit: vi.fn().mockResolvedValue(undefined),
    approve: vi.fn().mockResolvedValue(undefined),
  }
  render(
    <MemoryRouter initialEntries={['/approvals']}>
      <App
        session={{
          status: 'ready',
          displayName: 'Example',
          roles: [],
          permissions,
          brokerageId,
          approvals,
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  return { user, approvals }
}

it.each([
  ['approvals.approve', null],
  ['approvals.fetch', 'brokerage'],
])('denies direct links with %s and brokerage %s', (grant, id) => {
  const { approvals } = setup([grant], [], id)
  expect(screen.getByRole('heading', { name: 'Access denied' })).toHaveFocus()
  expect(screen.queryByRole('link', { name: 'Approvals' })).toBeNull()
  expect(approvals.list).not.toHaveBeenCalled()
})

it('requires both current grants and server eligibility to approve', async () => {
  setup(['approvals.fetch'], [row])
  expect(await screen.findByText('Sample claim')).toBeVisible()
  expect(screen.queryByRole('button', { name: /Approve|Submit request/ })).toBeNull()
})

it('hides self-approval even with the approval grant', async () => {
  setup(['approvals.fetch', 'approvals.approve'], [{ ...row, canApprove: false }])
  expect(await screen.findByText('Sample claim')).toBeVisible()
  expect(screen.queryByRole('button', { name: /Approve/ })).toBeNull()
})

it('focuses invalid fields, preserves the proposal on failure and reloads after submit', async () => {
  const { approvals, user } = setup(['approvals.fetch', 'approvals.submit'])
  expect(await screen.findByText('No requests yet.')).toBeVisible()
  const submit = screen.getByRole('button', { name: 'Submit request' })
  const description = screen.getByRole('textbox', { name: /Description/ })
  const amount = screen.getByRole('textbox', { name: /Amount/ })
  await user.selectOptions(screen.getByRole('combobox', { name: 'Transaction' }), 'ClaimPayment')
  await user.click(submit)
  expect(description).toHaveFocus()
  await user.type(description, 'Sample claim')
  await user.type(amount, '0')
  await user.click(submit)
  expect(amount).toHaveFocus()
  expect(approvals.submit).not.toHaveBeenCalled()
  await user.clear(amount)
  await user.type(amount, '500.01')
  await user.click(submit)
  expect(amount).toHaveFocus()
  expect(screen.getByText('Maximum £500.00')).toBeVisible()
  expect(approvals.submit).not.toHaveBeenCalled()
  await user.clear(amount)
  await user.type(amount, '500')
  approvals.submit.mockRejectedValueOnce(new ApprovalFailure(400))
  await user.click(submit)
  expect(await screen.findByRole('alert')).toHaveTextContent(/Check the transaction/)
  expect(description).toHaveValue('Sample claim')
  approvals.list.mockResolvedValueOnce({ rows: [row], maximum: 500 })
  await user.click(submit)
  expect(await screen.findByText('Request submitted.')).toBeVisible()
  expect(await screen.findByText('Sample claim')).toBeVisible()
  expect(approvals.submit).toHaveBeenCalledWith({
    transaction: 'ClaimPayment',
    amount: 500,
    description: 'Sample claim',
  })
})

it('requires explicit confirmation and blocks reapproval after success', async () => {
  const { user, approvals } = setup(['approvals.fetch', 'approvals.approve'], [row])
  await user.click(await screen.findByRole('button', { name: 'Approve Sample claim' }))
  expect(approvals.approve).not.toHaveBeenCalled()
  approvals.list.mockResolvedValueOnce({
    maximum: 500,
    rows: [{ ...row, status: 'Approved', checker: 'Reviewer', canApprove: false }],
  })
  await user.click(screen.getByRole('button', { name: 'Confirm approval' }))
  await waitFor(() => expect(approvals.approve).toHaveBeenCalledExactlyOnceWith('sample'))
  expect(await screen.findByText('Request approved.')).toBeVisible()
  expect(await screen.findByText(/Approved by Reviewer/)).toBeVisible()
  expect(screen.queryByRole('button', { name: /Approve/ })).toBeNull()
})

it('removes the queue and controls on a forbidden write, then rechecks the session on demand', async () => {
  const { user, approvals } = setup(['approvals.fetch', 'approvals.submit', 'approvals.approve'], [row])
  approvals.approve.mockRejectedValueOnce(new ApprovalFailure(403))
  await user.click(await screen.findByRole('button', { name: 'Approve Sample claim' }))
  await user.click(screen.getByRole('button', { name: 'Confirm approval' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Access denied.')
  expect(screen.queryByText('Sample claim')).toBeNull()
  expect(screen.queryByRole('button', { name: 'Submit request' })).toBeNull()
  expect(screen.queryByRole('button', { name: /Approve/ })).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Recheck access' }))
  expect(approvals.recheck).toHaveBeenCalledOnce()
})
