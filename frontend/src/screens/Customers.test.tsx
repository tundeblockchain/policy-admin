import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { it, expect, vi } from 'vitest'
import { App } from '../app/App'
import { CustomerError, type CustomerClient } from '../api/customerClient'
import { readDetails } from '../utils/customerForm'

function setup(permissions: string[], brokerageId: string | null = null, route = '/customers') {
  const customer = { reference: 'CUS-000123', givenNames: 'Morgan', surname: 'Sample' }
  const customers = {
    search: vi.fn<CustomerClient['search']>().mockResolvedValue([customer]),
    get: vi.fn<CustomerClient['get']>().mockRejectedValue(new CustomerError(404)),
    fetchPersonalRelationships: vi.fn(),
    savePersonalRelationship: vi.fn(),
    relationships: vi.fn<CustomerClient['relationships']>(),
    matches: vi.fn<CustomerClient['matches']>().mockResolvedValue([]),
    register: vi.fn<CustomerClient['register']>(),
    move: vi.fn<CustomerClient['move']>(),
  }
  const session = {
    status: 'ready' as const,
    displayName: 'Test user',
    roles: [],
    permissions,
    brokerageId,
    customers,
    signOut: vi.fn(),
  }
  render(
    <MemoryRouter initialEntries={[route]}>
      <App session={session} />
    </MemoryRouter>,
  )
  return { customers, user: userEvent.setup() }
}
const permissions = ['customers.fetch', 'customers.edit']
it('denies direct access without fetch permission and hides navigation', () => {
  const { customers } = setup(['customers.edit'], null, '/customers/CUS-000123')
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(screen.queryByRole('link', { name: 'Customers' })).toBeNull()
  expect(customers.get).not.toHaveBeenCalled()
})
it('keeps brokerage search read-only and clears results on a failed detail lookup', async () => {
  const { user, customers } = setup(permissions, 'brokerage-a')
  expect(screen.queryByRole('button', { name: 'Register customer' })).toBeNull()
  await user.click(await screen.findByRole('link', { name: /Morgan Sample/ }))
  expect(await screen.findByText('Customer not found.')).toBeVisible()
  expect(screen.queryByText(/Morgan Sample/)).toBeNull()
  expect(customers.get).toHaveBeenCalledWith('CUS-000123', expect.any(AbortSignal))
})
it('distinguishes failed searches from no matches and keeps the filter on retry', async () => {
  const { user, customers } = setup(['customers.fetch'])
  await screen.findByRole('link', { name: /Morgan Sample/ })
  customers.search.mockRejectedValueOnce(new CustomerError(503)).mockResolvedValueOnce([])
  await user.type(screen.getByLabelText('Search by name or reference'), 'Taylor')
  await user.click(screen.getByRole('button', { name: 'Search' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Unable to load customers')
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  expect(await screen.findByText('No matching customers.')).toBeVisible()
  expect(customers.search).toHaveBeenLastCalledWith('Taylor', expect.any(AbortSignal))
})
it('requires a complete registration and leaves marketing consent unset by default', async () => {
  const { user, customers } = setup(permissions)
  await user.click(screen.getByRole('button', { name: 'Register customer' }))
  await user.click(screen.getByRole('button', { name: 'Save customer' }))
  expect(customers.register).not.toHaveBeenCalled()
  expect(screen.getByLabelText('Email marketing')).toHaveValue('')
  const form = new FormData()
  form.set('marketingEmail', 'no')
  expect(readDetails(form).contact).toMatchObject({ marketingEmail: false, marketingPost: null })
})
