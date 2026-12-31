import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { Customer360 } from './Customer360'
import { CustomerError, type CustomerClient } from '../api/customerClient'
import { readDetails } from '../utils/customerForm'

function setup(change?: () => void) {
  const form = new FormData()
  form.set('givenNames', 'Ari')
  form.set('surname', 'Example')
  form.set('dateOfBirth', '1990-10-01')
  form.set('email', 'ari@example.test')
  const customer = {
    reference: 'CUS-000001',
    details: readDetails(form),
    checks: { identityStatus: 'Pending', screeningStatus: 'Pending' },
    addresses: [],
    medical: 'Restricted detail',
  }
  const relationships = vi.fn<CustomerClient['relationships']>().mockResolvedValue([])
  const client = {
    get: vi.fn(),
    register: vi.fn(),
    move: vi.fn(),
    search: vi.fn(),
    matches: vi.fn(),
    fetchPersonalRelationships: vi.fn().mockResolvedValue([]),
    savePersonalRelationship: vi.fn(),
    relationships,
  }
  render(
    <MemoryRouter>
      <Customer360 customer={customer} client={client} change={change} />
    </MemoryRouter>,
  )
  return { user: userEvent.setup(), relationships }
}
const tab = (name: string) => screen.getByRole('tab', { name })
const linked = {
  reference: 'CUS-000002',
  displayName: 'Lee Example',
  roles: ['Policyholder', 'Life assured'],
}

it('shows only authorised fields, retains editing, and exposes empty panels by keyboard', async () => {
  const change = vi.fn()
  const { user, relationships } = setup(change)
  expect(screen.getByRole('heading', { name: 'Ari Example' })).toHaveFocus()
  expect(screen.getByText('ari@example.test')).toBeVisible()
  expect(screen.queryByText('Restricted detail')).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Change address' }))
  expect(change).toHaveBeenCalledOnce()
  expect(relationships).not.toHaveBeenCalled()
  await user.click(tab('Overview'))
  for (const name of ['Relationships', 'Linked records', 'Notes', 'Attachments']) {
    await user.keyboard('{ArrowRight}{Enter}')
    expect(tab(name)).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByRole('tabpanel', { name })).toBeVisible()
    expect(await screen.findByText('No ' + name.toLowerCase() + ' to show.')).toBeVisible()
  }
})
it('retains separate role sets for a linked person and keeps read-only records locked', async () => {
  const { relationships, user } = setup()
  expect(screen.queryByRole('button', { name: 'Change address' })).toBeNull()
  relationships.mockResolvedValueOnce([linked, { ...linked, roles: ['Premium payer'] }])
  await user.click(tab('Relationships'))
  expect(relationships).toHaveBeenCalledWith('CUS-000001', expect.any(AbortSignal))
  const links = await screen.findAllByRole('link', { name: /Lee Example/ })
  expect(links).toHaveLength(2)
  expect(links[0]).toHaveAttribute('href', '/customers/CUS-000002')
  expect(screen.getByText('Policyholder · Life assured')).toBeVisible()
  expect(screen.getByText('Premium payer')).toBeVisible()
})
it('aborts an obsolete read and distinguishes errors from empty relationships', async () => {
  const { relationships, user } = setup()
  relationships
    .mockImplementationOnce(() => new Promise(() => {}))
    .mockRejectedValueOnce(new CustomerError(503))
  await user.click(tab('Relationships'))
  expect(screen.getByRole('status')).toHaveTextContent('Loading relationships')
  await user.click(tab('Overview'))
  expect(relationships.mock.calls[0][1].aborted).toBe(true)
  await user.click(tab('Relationships'))
  expect(await screen.findByRole('alert')).toHaveTextContent('Unable to load relationships.')
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  expect(await screen.findByText('No relationships to show.')).toBeVisible()
})
it('does not retry denied relationships automatically or render unavailable data', async () => {
  const { relationships, user } = setup()
  relationships.mockRejectedValueOnce(new CustomerError(403))
  await user.click(tab('Relationships'))
  expect(await screen.findByRole('alert')).toHaveTextContent('Access denied.')
  expect(screen.queryByRole('button', { name: 'Try again' })).toBeNull()
  expect(relationships).toHaveBeenCalledOnce()
})
