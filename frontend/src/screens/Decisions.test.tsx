import { screen, within } from '@testing-library/react'
import { expect, it } from 'vitest'
import { ApprovalFailure } from '../api/approvalClient'
import { row, setup } from './approvalTestSetup'

const checker = ['approvals.fetch', 'approvals.approve']
const maker = ['approvals.fetch', 'approvals.submit']
const pending = { ...row, canReject: true, canRefer: true }
const referred = {
  ...row,
  status: 'Referred' as const,
  reason: 'Correct amount',
  checker: 'Reviewer',
  canApprove: false,
  canResubmit: true,
}
const button = (name: string) => screen.findByRole('button', { name })

it('requires a reason before rejecting and displays the outcome', async () => {
  const { user, approvals } = setup(checker, [pending])
  await user.click(await button('Reject Sample claim'))
  const reason = screen.getByRole('textbox', { name: /Reason/ })
  const confirm = await button('Confirm rejection')
  await user.click(reason)
  await user.paste('   ')
  await user.click(confirm)
  expect(reason).toHaveFocus()
  expect(approvals.decide).not.toHaveBeenCalled()
  await user.click(reason)
  await user.paste('Duplicate payment')
  approvals.list.mockResolvedValueOnce({
    rows: [
      { ...row, status: 'Rejected', canApprove: false, checker: 'Reviewer', reason: 'Duplicate payment' },
    ],
    maximum: 500,
  })
  await user.click(confirm)
  expect(await screen.findByText('Request rejected.')).toBeVisible()
  expect(approvals.decide).toHaveBeenCalledExactlyOnceWith({
    id: row.id,
    action: 'reject',
    reason: 'Duplicate payment',
    revision: row.revision,
  })
  expect(await screen.findByText('Reason: Duplicate payment')).toBeVisible()
  expect(screen.queryByRole('button', { name: /Reject Sample/ })).toBeNull()
})

it('permits referral and preserves the reason on a conflict', async () => {
  const { user, approvals } = setup(checker, [pending])
  approvals.decide.mockRejectedValueOnce(new ApprovalFailure(409))
  await user.click(await button('Refer back Sample claim'))
  const dialog = within(screen.getByRole('dialog'))
  await user.click(dialog.getByRole('textbox', { name: /Reason/ }))
  await user.paste('Check amount')
  await user.click(await button('Confirm referral'))
  expect(await dialog.findByRole('alert')).toHaveTextContent(/Refresh the queue/)
  expect(dialog.getByRole('textbox', { name: /Reason/ })).toHaveValue('Check amount')
  expect(approvals.decide).toHaveBeenCalledExactlyOnceWith({
    id: row.id,
    action: 'refer',
    reason: 'Check amount',
    revision: row.revision,
  })
})

it('only offers the maker withdrawal on an eligible pending request', async () => {
  const { user, approvals } = setup(maker, [{ ...pending, canWithdraw: true }])
  await user.click(await button('Withdraw Sample claim'))
  await user.click(await button('Cancel'))
  expect(approvals.decide).not.toHaveBeenCalled()
  expect(screen.queryByRole('button', { name: /Approve|Reject|Refer back/ })).toBeNull()
  await user.click(await button('Withdraw Sample claim'))
  await user.click(await button('Confirm withdrawal'))
  expect(await screen.findByText('Request withdrawn.')).toBeVisible()
  expect(approvals.decide).toHaveBeenCalledExactlyOnceWith({
    id: row.id,
    action: 'withdraw',
    revision: row.revision,
  })
})

it('validates an amended amount and resubmits the referral without changing its transaction', async () => {
  const { user, approvals } = setup(maker, [referred])
  await user.click(await button('Resubmit Sample claim'))
  const dialog = within(screen.getByRole('dialog'))
  const description = dialog.getByRole('textbox', { name: /Description/ })
  const amount = dialog.getByRole('textbox', { name: /Amount/ })
  expect(description).toHaveValue(row.description)
  await user.clear(description)
  await user.click(description)
  await user.paste('Revised claim')
  await user.clear(amount)
  await user.click(amount)
  await user.paste('500.01')
  const confirm = await button('Confirm resubmission')
  await user.click(confirm)
  expect(amount).toHaveFocus()
  expect(approvals.decide).not.toHaveBeenCalled()
  await user.clear(amount)
  await user.click(amount)
  await user.paste('499.99')
  await user.click(confirm)
  expect(await screen.findByText('Request resubmitted.')).toBeVisible()
  expect(approvals.decide).toHaveBeenCalledExactlyOnceWith({
    id: row.id,
    action: 'resubmit',
    revision: row.revision,
    description: 'Revised claim',
    amount: 499.99,
  })
})

it('clears stale decisions while the successful referral reloads', async () => {
  const { user, approvals } = setup(checker, [pending])
  await user.click(await button('Refer back Sample claim'))
  approvals.list.mockReturnValueOnce(new Promise(() => {}))
  await user.click(await button('Confirm referral'))
  expect(await screen.findByText('Request referred back.')).toBeVisible()
  expect(screen.getByText('Loading requests…')).toBeVisible()
  expect(screen.queryByRole('dialog')).toBeNull()
  expect(screen.queryByRole('button', { name: /Sample claim/ })).toBeNull()
})

it('preserves an existing amount when the transaction normally has none', async () => {
  const { user, approvals } = setup(maker, [{ ...referred, transaction: 'RateChange', amount: 125 }])
  await user.click(await button('Resubmit Sample claim'))
  const dialog = within(screen.getByRole('dialog'))
  expect(dialog.getByRole('textbox', { name: /Amount/ })).toHaveValue('125')
  await user.click(await button('Confirm resubmission'))
  expect(await screen.findByText('Request resubmitted.')).toBeVisible()
  expect(approvals.decide).toHaveBeenCalledExactlyOnceWith({
    id: row.id,
    action: 'resubmit',
    revision: row.revision,
    description: row.description,
    amount: 125,
  })
})
