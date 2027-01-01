import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { quoteClient } from '../api/quoteClient'
import { Quotations } from './Quotations'
import { customerClient } from '../api/customerClient'
import { ConfigurationFailure } from '../api/configurationRequest'
import { CustomerQuotes } from '../components/CustomerQuotes'

function row(reference: string, full = false) {
  return {
    input: {
      kind: full ? 'Full' : 'Quick',
      proposedStartDate: '2031-01-01',
      firstLife: full
        ? { customerReference: 'CUS-000001', smoker: true, dateOfBirth: null }
        : { dateOfBirth: '1996-01-01', smoker: false, customerReference: null },
      secondLife: null,
      termYears: 20,
      lifeCoverGbp: 280000,
      frequency: 'Monthly',
    },
    quote: { reference, annualGbp: 360, regularInstalmentGbp: 30, lastInstalmentGbp: 30 },
    status: 'Calculated',
    revision: 1,
    expiresAt: '2030-12-31T00:00:00Z',
  }
}
const first = 'QUO-000001'
const second = 'QUO-000002'
function start(initial = '/quotes') {
  const request = vi.fn()
  const customers = customerClient({ getIdToken: vi.fn() }, new AbortController().signal, vi.fn(), vi.fn())
  const user = userEvent.setup()
  function show() {
    render(
      <MemoryRouter initialEntries={[initial]}>
        <Quotations client={quoteClient(request)} customers={customers} breakdown={false} />
      </MemoryRouter>,
    )
  }
  return { request, user, show }
}
const button = (name: string) => screen.getByRole('button', { name })
const timeout = 30000
it('requests only linked customer quotations and checks both lives', async () => {
  const joint = row(first, true)
  const request = vi
    .fn()
    .mockResolvedValue([
      { ...joint, input: { ...joint.input, secondLife: { customerReference: 'CUS-000002', smoker: false } } },
      row(second, true),
    ])
  render(
    <MemoryRouter>
      <CustomerQuotes client={quoteClient(request)} reference="CUS-000002" />
    </MemoryRouter>,
  )
  expect(await screen.findByRole('link', { name: /QUO-000001/ })).toBeVisible()
  expect(screen.queryByRole('link', { name: /QUO-000002/ })).toBeNull()
  expect(request).toHaveBeenCalledWith('quotes?customerReference=CUS-000002', expect.any(AbortSignal))
})
it('preserves selection order and prevents a fifth selection', { timeout }, async () => {
  const { request, user, show } = start()
  const rows = [first, second, 'QUO-000003', 'QUO-000004', 'QUO-000005'].map((ref) => row(ref))
  request.mockResolvedValueOnce(rows).mockResolvedValueOnce(rows.slice(0, 4).reverse())
  show()
  const checks = await screen.findAllByRole('checkbox')
  await user.click(checks[3])
  expect(button('Compare selected')).toBeDisabled()
  for (const check of checks.slice(0, 3).reverse()) await user.click(check)
  expect(checks[4]).toBeDisabled()
  await user.click(button('Compare selected'))
  const table = within(await screen.findByRole('table'))
  expect(table.getAllByRole('columnheader')[1]).toHaveTextContent('QUO-000004')
  expect(request).toHaveBeenLastCalledWith(
    'quotes?references=QUO-000004&references=QUO-000003&references=QUO-000002&references=QUO-000001',
    expect.any(AbortSignal),
  )
})
it('retains the chosen filter and shows both revisions after saving', { timeout }, async () => {
  const { request, user, show } = start()
  const original = row(first)
  const updated = { ...row(second), revision: 2, parentReference: first }
  request
    .mockResolvedValueOnce([original])
    .mockResolvedValueOnce(updated)
    .mockResolvedValueOnce([{ ...original, status: 'Superseded' }, updated])
  show()
  await user.type(await screen.findByLabelText(/Search by quote/), 'Quick')
  await user.click(within(screen.getByRole('link', { name: first })).getByText(/life cover/))
  expect(screen.queryByRole('button', { name: 'Accept quote' })).toBeNull()
  await user.click(button('Revise quote'))
  const cover = screen.getByLabelText(/Life cover/)
  expect(cover).toHaveValue('280000')
  await user.clear(cover)
  await user.type(cover, '250000')
  await user.click(button('Save revision'))
  expect(await screen.findByRole('heading', { name: second })).toBeVisible()
  expect(request).toHaveBeenCalledWith(
    'quotes/' + first + '/revise',
    expect.any(AbortSignal),
    expect.stringContaining('"lifeCoverGbp":250000'),
  )
  await user.click(screen.getByRole('link', { name: 'Back to saved quotes' }))
  expect(screen.getByLabelText(/Search by quote/)).toHaveValue('Quick')
})
it(
  'confirms acceptance before allowing conversion and guards the converted revision',
  { timeout },
  async () => {
    const { request, user, show } = start('/quotes?quote=' + first)
    const full = row(first, true)
    const accepted = { ...full, status: 'Accepted' }
    const converted = { ...full, status: 'Converted', applicationReference: 'APP-000001' }
    request
      .mockResolvedValueOnce([full])
      .mockResolvedValueOnce(accepted)
      .mockResolvedValueOnce([accepted])
      .mockResolvedValueOnce(converted)
      .mockResolvedValueOnce([converted])
    show()
    await user.click(await screen.findByRole('button', { name: 'Accept quote' }))
    await user.click(button('Confirm acceptance'))
    await user.click(await screen.findByRole('button', { name: 'Convert to application' }))
    await user.click(button('Confirm conversion'))
    expect(await screen.findByText(/APP-000001/)).toBeVisible()
    expect(screen.queryByRole('button', { name: 'Convert to application' })).toBeNull()
  },
)
it('offers manual recovery without replaying an unconfirmed repricing', { timeout }, async () => {
  const { request, user, show } = start('/quotes?quote=' + first)
  request
    .mockResolvedValueOnce([{ ...row(first), status: 'Expired' }])
    .mockRejectedValueOnce(new ConfigurationFailure(403, 'Access denied.'))
  show()
  await user.click(await screen.findByRole('button', { name: 'Reprice quote' }))
  await user.click(button('Confirm repricing'))
  expect(await screen.findByRole('alert')).toHaveTextContent('Access denied')
  expect(request).toHaveBeenCalledTimes(2)
})
