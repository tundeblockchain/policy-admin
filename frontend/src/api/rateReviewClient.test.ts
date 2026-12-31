import { afterEach, expect, it, vi } from 'vitest'
import { configurationRequest } from './configurationRequest'
import { rateReviewClient } from './rateReviewClient'
import { emptyFilters, validPage } from './rateReview'
import { rateRequest, page, item } from '../test/rateReviewFixture'
afterEach(() => vi.unstubAllGlobals())
const signal = new AbortController().signal
it('refuses inconsistent mappings and invalid precision data', () => {
  const valid = (data: unknown) => validPage(data, rateRequest.versionId, 1)
  expect(valid(page)).toBe(true)
  expect(valid({ ...page, rateVersionId: 'different' })).toBe(false)
  expect(valid({ ...page, page: 2 })).toBe(false)
  expect(valid({ ...page, items: [] })).toBe(false)
  expect(valid({ ...page, previousRateVersionId: null })).toBe(false)
  for (const fields of [
    { secondAge: null },
    { previousRate: '0' },
    { annualRate: 1.2 },
    { percentageChange: 'NaN' },
  ])
    expect(valid({ ...page, items: [{ ...item, ...fields }] })).toBe(false)
})
it('encodes active filters and exports all matching rows without pagination', async () => {
  const csv = new Blob(['header'], { type: 'text/csv' })
  const request = vi.fn().mockResolvedValueOnce(page).mockResolvedValueOnce(csv)
  const client = rateReviewClient(request)
  const filters = { age: '37', smoker: 'true', termYears: '20', benefitCode: 'Life', coverBand: 'A & B' }
  await client.fetchPage(rateRequest.id, rateRequest.versionId, filters, 1, signal)
  const path = 'publications/' + rateRequest.id + '/rates'
  const query = '?age=37&smoker=true&termYears=20&benefitCode=Life&coverBand=A+%26+B'
  expect(request).toHaveBeenCalledWith(path + query + '&page=1&pageSize=50', signal)
  expect(await client.exportRates(rateRequest.id, filters, page.previousRateVersionId, signal)).toBe(csv)
  expect(request).toHaveBeenCalledWith(
    path + '/export' + query + '&expectedPreviousRateVersionId=previous',
    signal,
    undefined,
    'csv',
  )
})
it('refuses non-CSV responses and refreshes access on export denial', async () => {
  const reload = vi.fn()
  const fetchFile = vi
    .fn()
    .mockResolvedValueOnce(new Response(null, { status: 409 }))
    .mockResolvedValueOnce(Response.json({}))
    .mockResolvedValueOnce(new Response(null, { status: 403 }))
  vi.stubGlobal('fetch', fetchFile)
  const client = rateReviewClient(
    configurationRequest({ getIdToken: vi.fn().mockResolvedValue('test') }, signal, vi.fn(), reload),
  )
  await expect(client.exportRates(rateRequest.id, emptyFilters, null, signal)).rejects.toThrow(
    /Refresh the comparison/,
  )
  expect(fetchFile).toHaveBeenCalledWith(
    '/api/publications/' +
      rateRequest.id +
      '/rates/export?expectedPreviousRateVersionId=00000000-0000-0000-0000-000000000000',
    expect.anything(),
  )
  await expect(client.exportRates(rateRequest.id, emptyFilters, null, signal)).rejects.toThrow(/CSV/)
  await expect(client.exportRates(rateRequest.id, emptyFilters, null, signal)).rejects.toThrow(
    /Access denied/,
  )
  expect(reload).toHaveBeenCalledOnce()
})
