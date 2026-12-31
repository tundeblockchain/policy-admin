import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'
import { App } from '../app/App'
import type { Approval } from '../api/approvals'

export const row: Approval = {
  id: 'sample',
  transaction: 'ClaimPayment',
  description: 'Sample claim',
  maker: 'Maker',
  checker: null,
  status: 'Pending',
  amount: 500,
  canApprove: true,
  revision: 5,
  reason: null,
  changedBy: 'Maker',
  dateModified: '2026-12-30T20:00:00Z',
  canReject: false,
  canRefer: false,
  canWithdraw: false,
  canResubmit: false,
}
export function setup(permissions: string[], rows: Approval[] = [], brokerageId: string | null = null) {
  const user = userEvent.setup()
  const approvals = {
    recheck: vi.fn(),
    list: vi.fn().mockResolvedValue({ rows, maximum: 500 }),
    submit: vi.fn().mockResolvedValue(undefined),
    decide: vi.fn().mockResolvedValue(undefined),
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
