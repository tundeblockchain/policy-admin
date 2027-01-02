import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { it, expect, vi } from 'vitest'
import { App } from '../app/App'
import { applicationClient } from '../api/applicationClient'
import { CombinedDecision } from '../api/underwriting'
import type { ConfigurationRequest } from '../api/configurationRequest'

const item = {
  quoteReference: 'QUO-000003',
  applicationReference: 'APP-000002',
  assignedTo: null,
  mine: false,
  evidenceCount: 2,
  overdueCount: 1,
  pendingApproval: false,
  completed: false,
  review: true,
  decision: CombinedDecision.AwaitingUnderwriting,
  accepted: false,
  offered: false,
}
function setup(request: ConfigurationRequest, broker = false) {
  const permissions = [
    'medical.fetch',
    'underwriting.manage',
    'quotes.calculate',
    'customers.fetch',
    'applications.manage',
  ]
  const user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={['/underwriting']}>
      <App
        session={{
          status: 'ready',
          displayName: 'Sam',
          roles: [broker ? 'Broker' : 'Staff'],
          brokerageId: broker ? 'broker' : null,
          permissions,
          signOut: vi.fn(),
          applications: applicationClient(request, !broker, permissions),
        }}
      />
    </MemoryRouter>,
  )
  return user
}
it(
  'allows paging over an empty conversion page and filters the scoped list',
  { timeout: 15000 },
  async () => {
    const request = vi
      .fn<ConfigurationRequest>()
      .mockResolvedValueOnce({ page: 1, items: [], hasMore: true })
      .mockResolvedValueOnce({
        page: 2,
        hasMore: false,
        items: [
          item,
          {
            ...item,
            quoteReference: 'QUO-000004',
            applicationReference: 'APP-000003',
            overdueCount: 0,
            evidenceCount: 0,
            completed: true,
            offered: true,
            review: false,
          },
        ],
      })
      .mockResolvedValueOnce({ page: 1, items: [item], hasMore: false })
      .mockResolvedValueOnce({
        page: 1,
        items: [{ ...item, applicationReference: 'APP-000003', completed: true }],
        hasMore: false,
      })
    const user = setup(request)
    await user.click(await screen.findByRole('button', { name: 'Next page' }))
    expect(await screen.findByRole('link', { name: /APP-000002/ })).toHaveAttribute(
      'href',
      '/quotes?quote=QUO-000003',
    )
    expect(request).toHaveBeenLastCalledWith(
      'applications/underwriting/queue',
      expect.any(AbortSignal),
      '{"page":2,"filter":1}',
    )
    await user.selectOptions(screen.getByLabelText(/Filter cases/), 'Overdue evidence')
    expect(request).toHaveBeenLastCalledWith(
      'applications/underwriting/queue',
      expect.any(AbortSignal),
      '{"page":1,"filter":7}',
    )
    expect(screen.queryByText('APP-000003')).toBeNull()
    expect(await screen.findByText(/Outstanding evidence 2/)).toBeVisible()
    await user.selectOptions(screen.getByLabelText(/Filter cases/), 'Completed')
    expect(screen.queryByText('APP-000002')).toBeNull()
    expect(await screen.findByText('APP-000003')).toBeVisible()
    expect(screen.getByRole('button', { name: 'Next page' })).toBeDisabled()
  },
)
it('blocks broker access before fetching the queue', async () => {
  const request = vi.fn<ConfigurationRequest>()
  setup(request, true)
  expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(request).not.toHaveBeenCalled()
})
it('rejects malformed queue entries without showing any reference', async () => {
  setup(
    vi
      .fn<ConfigurationRequest>()
      .mockResolvedValue({ page: 1, items: [{ ...item, decision: 999 }], hasMore: false }),
  )
  expect(await screen.findByRole('alert')).toBeVisible()
  expect(screen.queryByText('APP-000002')).toBeNull()
})
