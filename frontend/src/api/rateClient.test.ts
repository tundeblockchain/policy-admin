import { expect, it, vi } from 'vitest'
import { rateClient } from './rateClient'
import { version } from '../test/productFixture'
const file = new File(['synthetic'], 'rates.csv')
const upload = {
  file,
  productVersionId: version.productVersionId,
  effectiveFrom: version.effectiveFrom,
  effectiveTo: '',
}
it('uses multipart with open ends omitted and separate preview and draft endpoints', async () => {
  const request = vi
    .fn()
    .mockResolvedValueOnce({ rateVersionId: null, rowCount: 2, errors: [] })
    .mockResolvedValueOnce({ rateVersionId: 'draft', rowCount: 2, errors: [] })
  const signal = new AbortController().signal
  const client = rateClient(request)
  await client.importRates(upload, false, signal)
  await client.importRates(upload, true, signal)
  expect(request).toHaveBeenNthCalledWith(1, 'rate-imports/preview', signal, expect.any(FormData))
  expect(request).toHaveBeenNthCalledWith(2, 'rate-imports', signal, expect.any(FormData))
  const body: unknown = request.mock.calls[0][2]
  if (!(body instanceof FormData)) throw new Error()
  expect(body.get('effectiveTo')).toBeNull()
  expect(body.get('file')).toBe(file)
  expect(body.get('productVersionId')).toBe(version.productVersionId)
})
it('rejects an empty draft response and malformed error rows', async () => {
  const request = vi
    .fn()
    .mockResolvedValueOnce({ rateVersionId: null, rowCount: 2, errors: [] })
    .mockResolvedValueOnce({ rateVersionId: null, rowCount: 0, errors: [{}] })
  const signal = new AbortController().signal
  const client = rateClient(request)
  await expect(client.importRates(upload, true, signal)).rejects.toThrow()
  await expect(client.importRates(upload, false, signal)).rejects.toThrow()
})
