import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router'
import { App } from '../app/App'
import { PremiumFormulas } from './PremiumFormulas'
import { formula, defaults, product, rate, batch, saved } from '../test/formulaFixture'
import { ConfigurationFailure } from '../api/configurationRequest'
function setup() {
  return {
    fetchProducts: vi
      .fn()
      .mockResolvedValue({ versions: [product], rates: [rate, { ...rate, rateVersionId: 'other' }] }),
    fetchLibrary: vi
      .fn()
      .mockResolvedValue({ maxScenarios: 2, defaults, formulas: [formula], batches: [batch] }),
    fetchBatch: vi.fn().mockResolvedValue(saved),
    compare: vi.fn().mockResolvedValue(saved),
    saveFormula: vi.fn().mockResolvedValue({ ...formula, formulaVersionId: 'new' }),
  }
}
const button = (name: string) => screen.getByRole('button', { name })
const field = (label: string) => screen.getByLabelText(new RegExp(label))
async function open() {
  const user = userEvent.setup()
  const client = setup()
  render(<PremiumFormulas client={client} />)
  await user.selectOptions(await screen.findByLabelText(/Product version/), product.productVersionId)
  await screen.findByRole('button', { name: 'New formula' })
  return { client, user }
}
it('shows version and comparison references without the editors’ identities', async () => {
  await open()
  expect(screen.getByText(formula.formulaVersionId)).toBeVisible()
  expect(screen.getByText(batch.batchId)).toBeVisible()
  expect(screen.getByText('Half away from zero')).toBeVisible()
  expect(document.body).not.toHaveTextContent(formula.changedBy)
  expect(document.body).not.toHaveTextContent(batch.changedBy)
})
const formTimeout = 30000
it('denies broker access even when the profile includes the permission', () => {
  const formulas = setup()
  render(
    <MemoryRouter initialEntries={['/formulas']}>
      <App
        session={{
          status: 'ready',
          roles: ['Broker'],
          brokerageId: 'broker',
          permissions: ['rates.manage'],
          displayName: 'Sample',
          formulas,
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(formulas.fetchProducts).not.toHaveBeenCalled()
})
it(
  'rejects imprecise fees and preserves values after an unsuccessful save',
  { timeout: formTimeout },
  async () => {
    const { client, user } = await open()
    client.saveFormula.mockRejectedValueOnce(new ConfigurationFailure(400, 'Check the policy fee.'))
    await user.click(button('New formula'))
    const fee = field('Policy fee')
    await user.clear(fee)
    await user.type(fee, '2.123')
    await user.click(button('Save formula'))
    expect(fee).toHaveFocus()
    expect(client.saveFormula).not.toHaveBeenCalled()
    await user.keyboard('{Backspace}')
    await user.click(button('Save formula'))
    expect(await screen.findByRole('alert')).toHaveTextContent('Check the policy fee.')
    expect(fee).toHaveValue('2.12')
    await user.click(button('Save formula'))
    expect(await screen.findByRole('status')).toHaveTextContent('Formula saved.')
    expect(client.saveFormula).toHaveBeenLastCalledWith(
      { ...defaults, policyFeeGbp: 2.12 },
      expect.any(AbortSignal),
    )
  },
)
it('reopens saved current and proposed outcomes independently', async () => {
  const { user, client } = await open()
  await user.click(button('View comparison'))
  expect(await screen.findByText('£350.00 annually')).toBeVisible()
  expect(screen.getByText(/Rate 1\.0000000000000001 per/)).toBeVisible()
  expect(screen.getByText(/Final payment · £29.13/)).toBeVisible()
  expect(screen.getByText(/Missing joint-life rate/)).toBeVisible()
  expect(client.fetchBatch).toHaveBeenCalledWith(product.productVersionId, 'batch', expect.any(AbortSignal))
})
it(
  'sends selected versions and joint ages together and supports removing an added scenario',
  { timeout: formTimeout },
  async () => {
    const { user, client } = await open()
    await user.click(button('Compare premiums'))
    await user.click(button('Add scenario'))
    expect(button('Add scenario')).toBeDisabled()
    await user.click(button('Remove scenario 2'))
    for (const [label, value] of Object.entries({
      'Current formula': 'formula',
      'Proposed formula': 'formula',
      'Current rates': 'rates',
      'Proposed rates': 'other',
      'Payment frequency': 'Monthly',
      'Cover basis': 'Joint',
      'First smoking': 'no',
      'Second smoking': 'yes',
      'Life cover band': 'A',
    }))
      await user.selectOptions(field(label), value)
    for (const [label, value] of Object.entries({
      'Proposed start date': '2030-01-01',
      'First age': '35',
      'Second age': '36',
      Term: '20',
      'Life cover \\(£': '250000',
    }))
      await user.type(field(label), value)
    await user.click(button('Run and save comparison'))
    expect(await screen.findByText('£350.00 annually')).toBeVisible()
    expect(client.compare).toHaveBeenCalledWith(
      expect.objectContaining({
        scenarios: [
          {
            firstAge: 35,
            firstSmoker: false,
            secondAge: 36,
            secondSmoker: true,
            proposedStartDate: '2030-01-01',
            termYears: 20,
            frequency: 'Monthly',
            covers: [{ benefitCode: 'Life', coverGbp: 250000, coverBand: 'A' }],
          },
        ],
      }),
      expect.any(AbortSignal),
    )
  },
)
