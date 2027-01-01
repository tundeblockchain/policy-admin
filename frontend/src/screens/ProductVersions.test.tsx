import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { App } from '../app/App'
import { defaults, version } from '../test/productFixture'
import { ProductVersions } from './ProductVersions'
import { ConfigurationFailure } from '../api/configurationRequest'
const formTimeoutMs = 20000
const load = () => Promise.resolve({ defaults, versions: [] })
it('prevents a broker from opening product drafts even with a permission', () => {
  const fetchCatalog = vi.fn(load)
  render(
    <MemoryRouter initialEntries={['/products']}>
      <App
        session={{
          status: 'ready',
          displayName: 'Sample',
          permissions: ['products.manage'],
          roles: [],
          brokerageId: 'broker',
          products: { fetchCatalog, saveDraft: vi.fn() },
          signOut: vi.fn(),
        }}
      />
    </MemoryRouter>,
  )
  expect(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(fetchCatalog).not.toHaveBeenCalled()
})
it(
  'uses API defaults, keeps changes on failure and displays the saved draft',
  { timeout: formTimeoutMs },
  async () => {
    const user = userEvent.setup()
    const saveDraft = vi
      .fn()
      .mockRejectedValueOnce(new ConfigurationFailure(400, 'Check limits.'))
      .mockResolvedValue(version)
    render(<ProductVersions client={{ fetchCatalog: load, saveDraft }} />)
    await user.click(await screen.findByRole('button', { name: 'New version' }))
    expect(screen.getByRole('spinbutton', { name: /Rate decimal places/ })).toHaveValue(
      defaults.ratePrecision,
    )
    await user.type(screen.getByLabelText(/Effective from/), version.effectiveFrom)
    await user.type(screen.getByLabelText(/Minimum illness/), '500')
    await user.type(screen.getByLabelText(/Maximum illness/), '10000')
    await user.type(screen.getByLabelText(/Cover band codes/), 'A, B')
    const button = screen.getByRole('button', { name: 'Save draft' })
    expect(button).toBeDisabled()
    await user.type(screen.getByLabelText(/Upper limit for A/), '250000')
    await user.click(button)
    expect(await screen.findByRole('alert')).toHaveTextContent('Check limits.')
    expect(screen.getByLabelText(/Cover band codes/)).toHaveValue('A, B')
    await user.click(button)
    expect(await screen.findByRole('status')).toHaveTextContent('Draft saved')
    expect(saveDraft).toHaveBeenCalledWith(
      {
        ...defaults,
        effectiveFrom: version.effectiveFrom,
        effectiveTo: null,
        minimumCriticalIllnessGbp: 500,
        maximumCriticalIllnessGbp: 10000,
        coverBands: ['A', 'B'],
        bandUpperLimitsGbp: [250000],
      },
      expect.any(AbortSignal),
    )
    expect(screen.getByText('From 1 January 2030')).toBeVisible()
  },
)
it('retries failed loads without treating them as an empty catalogue', async () => {
  const user = userEvent.setup()
  const fetchCatalog = vi.fn(load).mockRejectedValueOnce(new Error())
  render(<ProductVersions client={{ fetchCatalog, saveDraft: vi.fn() }} />)
  await user.click(await screen.findByRole('button', { name: 'Retry' }))
  expect(await screen.findByText(/No product versions/)).toBeVisible()
})
