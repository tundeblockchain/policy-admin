import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { RateImports } from './RateImports'
import { version } from '../test/productFixture'
const file = new File(['synthetic'], 'rates.csv', { type: 'text/csv' })
const fetchRates = () => Promise.resolve({ versions: [version], rates: [] })
const checked = { rowCount: 2, rateVersionId: null, errors: [] }
const formTimeoutMs = 20000
it(
  'requires a fresh preview after changing the file and displays saved drafts',
  { timeout: formTimeoutMs },
  async () => {
    const user = userEvent.setup()
    const importRates = vi
      .fn()
      .mockResolvedValueOnce(checked)
      .mockResolvedValueOnce(checked)
      .mockResolvedValue({ ...checked, rateVersionId: 'test-id' })
    render(<RateImports client={{ fetchRates, importRates }} />)
    await user.selectOptions(await screen.findByRole('combobox'), version.productVersionId)
    const picker = screen.getByLabelText(/Rate file/)
    await user.upload(picker, file)
    await user.click(screen.getByRole('button', { name: 'Preview rates' }))
    expect(await screen.findByRole('status')).toHaveTextContent('Preview passed')
    const replacement = new File(['synthetic'], 'replacement.xlsx')
    await user.upload(picker, replacement)
    expect(screen.queryByRole('button', { name: 'Save rate draft' })).toBeNull()
    await user.click(screen.getByRole('button', { name: 'Preview rates' }))
    await user.click(await screen.findByRole('button', { name: 'Save rate draft' }))
    expect(await screen.findByText('Rate version test-id')).toBeVisible()
    expect(importRates).toHaveBeenLastCalledWith(
      {
        file: replacement,
        effectiveFrom: version.effectiveFrom,
        effectiveTo: '',
        productVersionId: version.productVersionId,
      },
      true,
      expect.any(AbortSignal),
    )
    expect(importRates).toHaveBeenCalledTimes(3)
  },
)
it('blocks saving when the server reports row errors', { timeout: formTimeoutMs }, async () => {
  const user = userEvent.setup()
  const importRates = vi
    .fn()
    .mockResolvedValue({ ...checked, errors: [{ code: 'Duplicate', row: 4, key: null }] })
  render(<RateImports client={{ fetchRates, importRates }} />)
  await user.selectOptions(await screen.findByRole('combobox'), version.productVersionId)
  await user.upload(screen.getByLabelText(/Rate file/), file)
  await user.click(screen.getByRole('button', { name: 'Preview rates' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Row 4 · Duplicate')
  expect(screen.queryByRole('button', { name: /Save/ })).toBeNull()
})
it('shows a missing product prerequisite', async () => {
  render(
    <RateImports
      client={{ fetchRates: vi.fn().mockResolvedValue({ versions: [], rates: [] }), importRates: vi.fn() }}
    />,
  )
  expect(await screen.findByRole('alert')).toHaveTextContent('Create a product version')
})
