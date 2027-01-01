import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { customerClient } from '../api/customerClient'
import { ConfigurationFailure } from '../api/configurationRequest'
import { quoteClient } from '../api/quoteClient'

const line = {
  benefitCode: 'Life',
  coverBand: 'A',
  coverGbp: 280000,
  annualRate: '1.25',
  baseGbp: 350,
  medicalLoadingGbp: 0,
  occupationalLoadingGbp: 0,
  feeGbp: 0,
  minimumAdjustmentGbp: 0,
  totalGbp: 350,
}
const quote = {
  reference: 'QUO-000001',
  annualGbp: 350,
  regularInstalmentGbp: 29.17,
  lastInstalmentGbp: 29.13,
  breakdown: { policyFeeGbp: 0, policyMinimumAdjustmentGbp: 0, benefits: [line] },
}
const button = (name: string) => screen.getByRole('button', { name })
const field = (name: RegExp) => screen.getByLabelText(name)
const formTimeoutMs = 30000

function setup(permissions: string[], role = 'Broker') {
  const user = userEvent.setup()
  const request = vi.fn().mockResolvedValue(quote)
  const customers = customerClient({ getIdToken: vi.fn() }, new AbortController().signal, vi.fn(), vi.fn())
  const search = vi
    .fn()
    .mockResolvedValue([{ reference: 'CUS-000001', givenNames: 'Sam', surname: 'Taylor' }])
  render(
    <MemoryRouter initialEntries={['/quotes?view=new']}>
      <App
        session={{
          status: 'ready',
          displayName: 'Sam',
          roles: [role],
          brokerageId: 'broker',
          permissions,
          signOut: vi.fn(),
          quotes: quoteClient(request),
          customers: { ...customers, search },
        }}
      />
    </MemoryRouter>,
  )
  return { user, request, search }
}
async function details(user: ReturnType<typeof userEvent.setup>) {
  await user.selectOptions(field(/Cover basis/), 'Single')
  await user.type(field(/Proposed start date/), '2031-01-01')
  await user.type(field(/Term \(years\)/), '20')
  await user.selectOptions(field(/Payment frequency/), 'Monthly')
  await user.selectOptions(field(/First smoking/), 'no')
  await user.type(field(/Life cover/), '280000')
}
it.each([
  ['Broker', []],
  ['Broker Read-Only', ['quotes.calculate']],
] as const)('denies %s without writable access', (role, permissions) => {
  const { request } = setup([...permissions], role)
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(request).not.toHaveBeenCalled()
})
it(
  'retains inputs on failure and hides unpermitted details even if sent by the API',
  { timeout: formTimeoutMs },
  async () => {
    const { user, request } = setup(['quotes.calculate'])
    expect(screen.queryByRole('button', { name: 'Full quote' })).toBeNull()
    expect(button('Calculate quote')).toBeDisabled()
    await details(user)
    await user.type(field(/First date of birth/), '1996-01-01')
    request.mockRejectedValueOnce(new ConfigurationFailure(400, 'Bad request', 'MissingRate'))
    await user.click(button('Calculate quote'))
    expect(await screen.findByRole('alert')).toHaveTextContent('No applicable rate')
    expect(field(/Life cover/)).toHaveValue('280000')
    await user.click(button('Calculate quote'))
    expect(await screen.findByRole('heading', { name: quote.reference })).toHaveFocus()
    expect(screen.getByText('Final payment · £29.13')).toBeVisible()
    expect(screen.queryByText('Premium breakdown')).toBeNull()
    await user.click(button('New quote'))
    expect(field(/First date of birth/)).toHaveValue('')
  },
)
it(
  'links a scoped customer without sending the quick quote birth date',
  { timeout: formTimeoutMs },
  async () => {
    const { user, request, search } = setup(['quotes.calculate', 'customers.fetch', 'quotes.breakdown'])
    await user.type(field(/First date of birth/), '1996-01-01')
    await user.click(button('Full quote'))
    expect(screen.queryByLabelText(/First date of birth/)).toBeNull()
    await details(user)
    await user.click(button('Select first customer'))
    const dialog = within(screen.getByRole('dialog'))
    await user.type(dialog.getByLabelText(/Find a customer/), 'Sam')
    await user.click(dialog.getByRole('button', { name: 'Search' }))
    await user.click(await dialog.findByRole('button', { name: /Select Sam Taylor/ }))
    expect(search).toHaveBeenCalledWith('Sam', expect.any(AbortSignal))
    await user.selectOptions(field(/First smoking/), 'no')
    expect(request).not.toHaveBeenCalled()
    await user.click(button('Calculate quote'))
    expect(await screen.findByText(/Band A/)).toBeVisible()
    expect(request).toHaveBeenCalledWith(
      'quotes',
      expect.any(AbortSignal),
      expect.stringContaining('"customerReference":"CUS-000001"'),
    )
    expect(request).not.toHaveBeenCalledWith(
      'quotes',
      expect.any(AbortSignal),
      expect.stringContaining('dateOfBirth'),
    )
  },
)
