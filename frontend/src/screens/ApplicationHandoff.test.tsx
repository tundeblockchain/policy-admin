import { render, screen, within, waitForElementToBeRemoved } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { applicationClient } from '../api/applicationClient'
import { ConfigurationFailure } from '../api/configurationRequest'
import { customerClient } from '../api/customerClient'
import { quoteClient } from '../api/quoteClient'

const terms = { proposedStartDate: '2031-01-01', termYears: 20, lifeCoverGbp: 280000, frequency: 'Monthly' }
const quote = { reference: 'QUO-000001', annualGbp: 360, regularInstalmentGbp: 30, lastInstalmentGbp: 30 }
const summary = {
  ...terms,
  applicationReference: 'APP-000001',
  quoteReference: quote.reference,
  customerReferences: ['CUS-000001', 'CUS-000002'],
  expiresAt: '2099-04-01T12:00:00Z',
  annualGbp: quote.annualGbp,
}
const converted = {
  input: {
    ...terms,
    kind: 'Full',
    firstLife: { customerReference: summary.customerReferences[0], smoker: false },
    secondLife: { customerReference: summary.customerReferences[1], smoker: false },
  },
  quote,
  status: 'Converted',
  revision: 1,
  expiresAt: '2030-12-31T00:00:00Z',
  applicationReference: summary.applicationReference,
}
const open = () => screen.findByRole('button', { name: 'Open application' })
function setup(manage = true) {
  const user = userEvent.setup()
  const request = vi.fn()
  const permissions = ['quotes.calculate', 'customers.fetch']
  if (manage) permissions.push('applications.manage')
  render(
    <MemoryRouter initialEntries={['/quotes?quote=' + quote.reference]}>
      <App
        session={{
          status: 'ready',
          displayName: 'Sam',
          roles: ['Broker'],
          brokerageId: 'broker',
          permissions,
          signOut: vi.fn(),
          quotes: quoteClient(vi.fn().mockResolvedValue([converted])),
          applications: applicationClient(request),
          customers: customerClient({ getIdToken: vi.fn() }, new AbortController().signal, vi.fn(), vi.fn()),
        }}
      />
    </MemoryRouter>,
  )
  return { user, request }
}

const timeout = 15000
it('keeps the handoff read only without application access', { timeout }, async () => {
  const { request } = setup(false)
  expect(await screen.findByText('Application · APP-000001')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Open application' })).toBeNull()
  expect(request).not.toHaveBeenCalled()
})

it('opens the exact joint application by keyboard and resumes after closing', { timeout }, async () => {
  const { user, request } = setup()
  request.mockResolvedValue(summary)
  const trigger = await open()
  expect(request).not.toHaveBeenCalled()
  trigger.focus()
  await user.keyboard('{Enter}')
  const dialog = await screen.findByRole('dialog', { name: 'Application APP-000001' })
  expect(request).toHaveBeenCalledWith('applications/APP-000001/open', expect.any(AbortSignal), '{}')
  const detail = within(dialog)
  expect(await detail.findByText('CUS-000001')).toBeVisible()
  expect(detail.getByText('CUS-000002')).toBeVisible()
  expect(detail.getByText('£280,000.00 life cover')).toBeVisible()
  expect(detail.getByText(/20 years from 1 January 2031/)).toBeVisible()
  await user.keyboard('{Escape}')
  await waitForElementToBeRemoved(dialog)
  await user.click(await open())
  expect(request).toHaveBeenCalledTimes(2)
})

it('allows a manual retry after the questionnaire becomes available', { timeout }, async () => {
  const { user, request } = setup()
  request.mockRejectedValueOnce(new ConfigurationFailure(409, 'Conflict')).mockResolvedValueOnce(summary)
  await user.click(await open())
  expect(await screen.findByRole('alert')).toHaveTextContent('exactly one questionnaire')
  expect(request).toHaveBeenCalledTimes(1)
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  expect(await screen.findByText(/Each life requires/)).toBeVisible()
})

it('rejects a mismatched life without showing the unrelated record', { timeout }, async () => {
  const { user, request } = setup()
  request.mockResolvedValue({ ...summary, customerReferences: ['CUS-000001', 'CUS-999999'] })
  await user.click(await open())
  expect(await screen.findByRole('alert')).toHaveTextContent('Could not verify')
  expect(screen.queryByText('CUS-999999')).toBeNull()
})
