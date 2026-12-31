import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import type { MergeClient } from '../api/mergeClient'
import { CustomerError } from '../api/customerClient'

const mergeGrants = ['customers.fetch', 'customers.approve']
const both = ['approvals.fetch', ...mergeGrants]
function setup(permissions: string[], route = '/approvals', brokerageId: string | null = null) {
  const user = userEvent.setup()
  const approvals = {
    list: vi.fn().mockResolvedValue({ rows: [], maximum: 500 }),
    submit: vi.fn(),
    decide: vi.fn(),
    recheck: vi.fn(),
  }
  const merges = {
    propose: false,
    decide: true,
    list: vi.fn<MergeClient['list']>().mockResolvedValue([]),
    act: vi.fn(),
    submit: vi.fn(),
    compare: vi.fn(),
  }
  render(
    <MemoryRouter initialEntries={[route]}>
      <App
        session={{
          status: 'ready',
          displayName: 'Reviewer',
          roles: [],
          permissions,
          brokerageId,
          approvals,
          merges,
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  return { user, approvals, merges }
}
const tab = (name: string) => screen.getByRole('tab', { name })

it('offers only customer merges to an authorised merge-only reviewer', async () => {
  const { approvals } = setup(mergeGrants)
  expect(screen.getByRole('link', { name: 'Approvals' })).toHaveAttribute('aria-current', 'page')
  expect(tab('Customer merges')).toHaveAttribute('aria-selected', 'true')
  expect(screen.queryByRole('tab', { name: 'Requests' })).toBeNull()
  expect(await screen.findByText('No merge requests to review.')).toBeVisible()
  expect(approvals.list).not.toHaveBeenCalled()
})

it.each([
  { permissions: ['customers.fetch'], brokerage: null },
  { permissions: ['customers.approve'], brokerage: null },
  { permissions: both, brokerage: 'brokerage' },
])('denies queues with $permissions and brokerage $brokerage', ({ permissions, brokerage }) => {
  const { approvals, merges } = setup(permissions, '/approvals?queue=merges', brokerage)
  expect(screen.getByRole('heading', { name: 'Access denied' })).toHaveFocus()
  expect(screen.queryByRole('link', { name: 'Approvals' })).toBeNull()
  expect(approvals.list).not.toHaveBeenCalled()
  expect(merges.list).not.toHaveBeenCalled()
})

it('blocks a direct request for a restricted queue without reading either list', async () => {
  const { approvals, merges, user } = setup(['approvals.fetch'], '/approvals?queue=merges')
  expect(screen.getByRole('alert')).toHaveTextContent('unavailable')
  expect(approvals.list).not.toHaveBeenCalled()
  expect(merges.list).not.toHaveBeenCalled()
  await user.click(tab('Requests'))
  expect(await screen.findByText('No requests yet.')).toBeVisible()
})

it('switches queues by keyboard, retries a failed load and cancels reads on navigation', async () => {
  const { approvals, merges, user } = setup(both)
  expect(await screen.findByText('No requests yet.')).toBeVisible()
  expect(merges.list).not.toHaveBeenCalled()
  merges.list.mockRejectedValueOnce(new CustomerError(503))
  await user.click(tab('Requests'))
  await user.keyboard('{ArrowRight}{Enter}')
  expect(await screen.findByRole('alert')).toHaveTextContent('Unable to load merge requests')
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  expect(await screen.findByText('No merge requests to review.')).toBeVisible()
  const signal = merges.list.mock.calls[1][0]
  await user.click(tab('Requests'))
  expect(signal.aborted).toBe(true)
  expect(await screen.findByText('No requests yet.')).toBeVisible()
  expect(approvals.list).toHaveBeenCalledTimes(2)
})
