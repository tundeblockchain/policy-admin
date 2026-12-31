import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { RateReviewDialog } from './RateReviewDialog'
import { ConfigurationFailure } from '../api/configurationRequest'
import { page, item, rateRequest } from '../test/rateReviewFixture'
import { emptyFilters } from '../api/rateReview'
import { downloadRates } from '../utils/downloadRates'
vi.mock('../utils/downloadRates', () => ({ downloadRates: vi.fn() }))
const button = (name: string) => screen.getByRole('button', { name })
function setup() {
  const fetchPage = vi.fn().mockResolvedValueOnce(page)
  const exportRates = vi.fn().mockResolvedValue(new Blob(['file']))
  const user = userEvent.setup()
  render(<RateReviewDialog row={rateRequest} client={{ fetchPage, exportRates }} close={vi.fn()} />)
  return { user, fetchPage, exportRates }
}
const interactionTimeoutMs = 20000
it(
  'requires a refresh after a comparison conflict and exports the refreshed baseline',
  { timeout: interactionTimeoutMs },
  async () => {
    const { user, fetchPage, exportRates } = setup()
    vi.mocked(downloadRates).mockClear()
    exportRates.mockRejectedValueOnce(new ConfigurationFailure(409, 'Refresh the comparison.'))
    await user.click(await screen.findByRole('button', { name: 'Download CSV' }))
    expect(await screen.findByText('Refresh the comparison.')).toBeVisible()
    expect(button('Download CSV')).toBeDisabled()
    expect(downloadRates).not.toHaveBeenCalled()
    fetchPage.mockResolvedValueOnce({ ...page, previousRateVersionId: 'new-id' })
    await user.click(button('Refresh comparison'))
    await user.click(await screen.findByRole('button', { name: 'Download CSV' }))
    expect(exportRates).toHaveBeenLastCalledWith(
      rateRequest.id,
      emptyFilters,
      'new-id',
      expect.any(AbortSignal),
    )
  },
)
it(
  'preserves precision, paginates and distinguishes zero and missing rates',
  { timeout: interactionTimeoutMs },
  async () => {
    const { user, fetchPage } = setup()
    expect(await screen.findByText(item.annualRate)).toBeVisible()
    expect(screen.getByText('+25.00%')).toBeVisible()
    expect(button('Previous')).toBeDisabled()
    fetchPage.mockResolvedValueOnce({
      ...page,
      page: 2,
      items: [{ ...item, previousRate: '0', percentageChange: null }],
    })
    await user.click(button('Next'))
    expect(await screen.findByText('Zero baseline')).toBeVisible()
    expect(button('Next')).toBeDisabled()
    expect(fetchPage).toHaveBeenLastCalledWith(
      rateRequest.id,
      rateRequest.versionId,
      emptyFilters,
      2,
      expect.any(AbortSignal),
    )
    fetchPage.mockResolvedValueOnce({
      ...page,
      items: [{ ...item, previousRate: null, percentageChange: null }],
    })
    await user.click(button('Previous'))
    expect(await screen.findByText('No match')).toBeVisible()
  },
)
it(
  'applies both life filters together and downloads the applied selection',
  { timeout: interactionTimeoutMs },
  async () => {
    const { user, fetchPage, exportRates } = setup()
    await user.type(screen.getByRole('spinbutton', { name: 'Age' }), '37')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Smoker' }), 'true')
    expect(button('Download CSV')).toBeDisabled()
    fetchPage.mockResolvedValueOnce({ ...page, items: [{ ...item, percentageChange: '-2.00' }] })
    await user.click(button('Apply filters'))
    expect(await screen.findByText('-2.00%')).toBeVisible()
    await user.click(button('Download CSV'))
    expect(exportRates).toHaveBeenCalledWith(
      rateRequest.id,
      { ...emptyFilters, age: '37', smoker: 'true' },
      page.previousRateVersionId,
      expect.any(AbortSignal),
    )
    expect(downloadRates).toHaveBeenCalledWith(rateRequest.id, expect.any(Blob))
    fetchPage.mockResolvedValueOnce({ ...page, totalCount: 0, items: [] })
    await user.click(button('Clear filters'))
    expect(await screen.findByText('No matching rates.')).toBeVisible()
    expect(button('Download CSV')).toBeDisabled()
  },
)
