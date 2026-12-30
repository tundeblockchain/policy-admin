import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import type { Session } from '../state/session'
import { App } from '../app/App'

const staff = {
  status: 'ready',
  displayName: 'Sam Taylor',
  roles: ['Staff'],
  permissions: ['dashboard.view', 'internal.view'],
  brokerageId: null,
  signOut: vi.fn(),
} satisfies Session

function page(session: Session) {
  return (
    <MemoryRouter initialEntries={['/dashboard?role=staff&permission=internal.view']}>
      <App session={session} />
    </MemoryRouter>
  )
}

it('removes staff capabilities and private details on expiry', async () => {
  const view = render(page(staff))
  expect(screen.getByText('Internal workspace')).toBeVisible()
  expect(screen.getByText('Assigned roles: Staff')).toBeVisible()
  expect(screen.getByText('View internal information')).toBeVisible()
  expect(screen.getByText('Welcome, Sam Taylor')).toBeVisible()
  view.rerender(page({ status: 'signedOut' }))
  expect(await screen.findByLabelText(/Work email/)).toBeVisible()
  expect(screen.queryByText(/Sam Taylor/)).toBeNull()
  expect(screen.queryByText('View internal information')).toBeNull()
})

it('keeps brokerage access scoped despite a crafted URL or conflicting permission', () => {
  const broker = {
    ...staff,
    displayName: 'Alex Morgan',
    roles: ['Broker'],
    brokerageId: 'demo-brokerage-a',
    permissions: ['dashboard.view'],
  }
  const view = render(page(broker))
  expect(screen.getByText('Broker workspace')).toBeVisible()
  expect(screen.getByText('Assigned roles: Broker')).toBeVisible()
  expect(screen.getByText('demo-brokerage-a')).toBeVisible()
  expect(screen.getByText('View dashboard')).toBeVisible()
  expect(screen.queryByText('View internal information')).toBeNull()
  view.rerender(page({ ...broker, permissions: staff.permissions }))
  expect(screen.queryByText('Internal workspace')).toBeNull()
  expect(screen.queryByText('View internal information')).toBeNull()
})

it('requires the dashboard permission on direct entry even for staff', () => {
  render(page({ ...staff, permissions: ['internal.view'] }))
  expect(screen.getByText(/No permissions/)).toBeVisible()
  expect(screen.queryByRole('link', { name: 'Dashboard' })).toBeNull()
  expect(screen.queryByText('Internal workspace')).toBeNull()
  expect(screen.queryByText('View internal information')).toBeNull()
})
