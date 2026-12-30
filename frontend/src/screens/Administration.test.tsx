import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { AdminFailure, type Directory } from '../api/adminClient'

const data: Directory = {
  users: [
    {
      uid: '1',
      username: 'sample',
      displayName: 'Sam',
      active: true,
      brokerageId: null,
      roles: ['Staff'],
      revision: 2,
    },
  ],
  roles: [
    { name: 'Staff', permissions: ['users.fetch'], revision: 1 },
    { name: 'Claims', permissions: [], revision: 1 },
  ],
  permissions: ['users.fetch', 'users.edit', 'users.approve'],
}
function setup(area: string, permissions: string[], brokerageId: string | null = null) {
  const admin = { read: vi.fn().mockResolvedValue(data), save: vi.fn().mockResolvedValue(undefined) }
  const user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={['/admin/' + area]}>
      <App
        session={{
          status: 'ready',
          signOut: vi.fn(),
          displayName: 'Test',
          roles: ['System Administrator'],
          permissions,
          brokerageId,
          admin,
        }}
      />
    </MemoryRouter>,
  )
  return { user, admin }
}

it.each([
  ['users', ['users.edit'], null],
  ['roles', ['roles.fetch'], 'demo'],
] as const)('blocks direct entry to %s without valid grants', (area, permissions, id) => {
  const { admin } = setup(area, [...permissions], id)
  expect(screen.getByRole('heading', { name: 'Access denied' })).toHaveFocus()
  expect(screen.queryByRole('link', { name: /Roles|Users/ })).toBeNull()
  expect(admin.read).not.toHaveBeenCalled()
})

it('keeps templates read only without edit permission', async () => {
  setup('roles', ['roles.fetch', 'roles.approve'])
  expect(await screen.findByText('Staff')).toBeVisible()
  expect(screen.queryByRole('button', { name: /Edit|Create/ })).toBeNull()
})

it('focuses invalid name and creates a role with independent approval', async () => {
  const { user, admin } = setup('roles', ['roles.fetch', 'roles.edit'])
  await user.click(await screen.findByRole('button', { name: 'Create role' }))
  const save = screen.getByRole('button', { name: 'Save changes' })
  await user.click(save)
  const input = screen.getByLabelText(/Role name/)
  expect(input).toHaveFocus()
  await user.type(input, 'Reviewer')
  await user.click(screen.getByLabelText('users.approve'))
  await user.click(save)
  expect(admin.save).toHaveBeenCalledWith({ name: 'Reviewer', permissions: ['users.approve'] })
})

it('retains template edits after a conflict', async () => {
  const { user, admin } = setup('roles', ['roles.fetch', 'roles.edit'])
  admin.save.mockRejectedValueOnce(new AdminFailure(409))
  await user.click(await screen.findByRole('button', { name: 'Edit Staff' }))
  await user.click(screen.getByLabelText('users.edit'))
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  expect(await screen.findByRole('alert')).toHaveTextContent(/active administrator/)
  expect(screen.getByLabelText('users.edit')).toBeChecked()
  expect(admin.save).toHaveBeenCalledWith({
    name: 'Staff',
    revision: 1,
    permissions: ['users.fetch', 'users.edit'],
  })
})

it('assigns multiple roles while preserving user state and revision', async () => {
  const { user, admin } = setup('users', ['roles.fetch', 'users.fetch', 'users.edit'])
  await user.click(await screen.findByRole('button', { name: 'Edit Sam' }))
  await user.click(screen.getByLabelText('Claims'))
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  await waitFor(() =>
    expect(admin.save).toHaveBeenCalledWith({
      uid: '1',
      revision: 2,
      roles: ['Staff', 'Claims'],
      active: true,
    }),
  )
})
