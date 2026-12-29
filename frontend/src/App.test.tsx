import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from './App'

it('blocks unsigned access even with a role query', async () => {
  render(
    <MemoryRouter initialEntries={['/dashboard?role=staff']}>
      <App session={{ status: 'signedOut' }} />
    </MemoryRouter>,
  )
  expect(await screen.findByLabelText(/Work email/)).toBeDisabled()
  expect(screen.queryByText('Dashboard')).toBeNull()
})

it('navigates an empty profile and offers sign out', async () => {
  const user = userEvent.setup()
  const signOut = vi.fn()
  render(
    <MemoryRouter>
      <App
        session={{
          status: 'ready',
          displayName: 'Alex',
          roles: [],
          permissions: [],
          brokerageId: null,
          signOut,
        }}
      />
    </MemoryRouter>,
  )
  expect(await screen.findByText(/No permissions/)).toBeVisible()
  await user.click(screen.getByRole('link', { name: 'View account' }))
  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('My account')
  await user.click(screen.getByRole('button', { name: 'Sign out' }))
  expect(signOut).toHaveBeenCalledOnce()
})

it('keeps loading, failure and denied states distinct', async () => {
  const retry = vi.fn()
  const user = userEvent.setup()
  const view = render(
    <MemoryRouter>
      <App session={{ status: 'loading' }} />
    </MemoryRouter>,
  )
  expect(screen.getByRole('status')).toBeVisible()
  view.rerender(
    <MemoryRouter>
      <App session={{ status: 'error', retry }} />
    </MemoryRouter>,
  )
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  expect(retry).toHaveBeenCalledOnce()
  view.rerender(
    <MemoryRouter>
      <App session={{ status: 'denied', signOut: vi.fn() }} />
    </MemoryRouter>,
  )
  expect(await screen.findByText('Access denied')).toBeVisible()
  expect(screen.queryByText('Try again')).toBeNull()
})

it('handles a trailing slash, moves focus and clears the previous profile during an identity switch', async () => {
  const user = userEvent.setup()
  const view = render(
    <MemoryRouter initialEntries={['/Account/']}>
      <App
        session={{
          status: 'ready',
          displayName: 'Sample Broker',
          roles: ['Broker'],
          permissions: ['dashboard.view'],
          brokerageId: 'demo-brokerage-a',
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  expect(screen.getByRole('heading', { name: 'My account' })).toHaveFocus()
  await user.click(screen.getByRole('link', { name: 'Back to dashboard' }))
  expect(screen.getByRole('heading', { name: 'Dashboard' })).toHaveFocus()
  view.rerender(
    <MemoryRouter>
      <App session={{ status: 'loading' }} />
    </MemoryRouter>,
  )
  expect(screen.queryByText('demo-brokerage-a')).not.toBeInTheDocument()
  expect(screen.queryAllByText('Sample Broker')).toHaveLength(0)
})

it('focuses invalid fields, blocks duplicate submissions and never displays provider errors', async () => {
  let reject!: (error: Error) => void
  const signIn = vi.fn(
    () =>
      new Promise<void>((_, failed) => {
        reject = failed
      }),
  )
  const user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={['/login']}>
      <App session={{ status: 'signedOut', signIn }} />
    </MemoryRouter>,
  )
  const submit = screen.getByRole('button', { name: 'Sign in' })
  const email = screen.getByLabelText(/Work email/)
  const password = screen.getByLabelText(/Password/)
  await user.click(submit)
  expect(email).toHaveFocus()
  await user.type(email, 'staff@example.test')
  await user.click(submit)
  expect(password).toHaveFocus()
  await user.type(password, 'example')
  await user.dblClick(submit)
  expect(signIn).toHaveBeenCalledOnce()
  expect(submit).toBeDisabled()
  reject(new Error('sensitive provider details'))
  expect(await screen.findByRole('alert')).toHaveTextContent('Could not sign in')
  expect(screen.queryByText(/sensitive provider/)).not.toBeInTheDocument()
  expect(email).toHaveValue('staff@example.test')
  expect(submit).toBeEnabled()
})

it('returns focus to the navigation trigger on Escape', async () => {
  const user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={['/dashboard']}>
      <App
        session={{
          status: 'ready',
          displayName: 'Staff',
          roles: ['Staff'],
          permissions: ['internal.view'],
          brokerageId: null,
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  const trigger = screen.getByRole('button', { name: 'Open navigation' })
  await user.click(trigger)
  await user.keyboard('{Escape}')
  await waitFor(() => expect(trigger).toHaveFocus())
})
