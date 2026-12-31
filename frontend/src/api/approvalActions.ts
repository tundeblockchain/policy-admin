import type { Approval, Proposal } from './approvals'

export const actions = ['approve', 'reject', 'refer', 'withdraw', 'resubmit'] as const
export type Action = (typeof actions)[number]
export type Decision = {
  id: string
  action: Action
  revision: number
  reason?: string
  description?: Proposal['description']
  amount?: Proposal['amount']
}
export const labels = {
  approve: { button: 'Approve', confirm: 'Confirm approval', success: 'Request approved.' },
  reject: { button: 'Reject', confirm: 'Confirm rejection', success: 'Request rejected.' },
  refer: { button: 'Refer back', confirm: 'Confirm referral', success: 'Request referred back.' },
  withdraw: { button: 'Withdraw', confirm: 'Confirm withdrawal', success: 'Request withdrawn.' },
  resubmit: { button: 'Resubmit', confirm: 'Confirm resubmission', success: 'Request resubmitted.' },
}
export function availableActions(row: Approval, permissions: string[]) {
  const maker = permissions.includes('approvals.submit')
  const checker = permissions.includes('approvals.approve')
  const pending = row.status === 'Pending'
  const allowed = {
    approve: pending && checker && row.canApprove,
    reject: pending && checker && row.canReject,
    refer: pending && checker && row.canRefer,
    withdraw: pending && maker && row.canWithdraw,
    resubmit: row.status === 'Referred' && maker && row.canResubmit,
  }
  return actions.filter((action) => allowed[action])
}
