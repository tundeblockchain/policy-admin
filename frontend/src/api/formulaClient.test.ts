import { it, expect, vi } from 'vitest'
import { formulaClient } from './formulaClient'
import { formula, defaults, batch, saved, product } from '../test/formulaFixture'
const signal = new AbortController().signal
const id = product.productVersionId
it('fetches product-scoped defaults, formulas and history', async () => {
  const request = vi
    .fn()
    .mockResolvedValueOnce({ ...defaults, maxScenarios: 2 })
    .mockResolvedValueOnce([formula])
    .mockResolvedValueOnce([batch])
  const library = await formulaClient(request).fetchLibrary(id, signal)
  expect(library.defaults).toEqual({ ...defaults, maxScenarios: 2 })
  expect(library.formulas).toEqual([formula])
  expect(library.batches).toEqual([batch])
  expect(request).toHaveBeenCalledWith('formulas/defaults?productVersionId=' + id, signal)
})
it('rejects foreign product details or mismatched batch IDs', async () => {
  const client = formulaClient(vi.fn().mockResolvedValue(saved))
  await expect(client.fetchBatch('foreign', 'batch', signal)).rejects.toThrow()
  await expect(client.fetchBatch(id, 'wrong', signal)).rejects.toThrow()
  await expect(client.fetchBatch(id, 'batch', signal)).resolves.toEqual(saved)
})
it('blocks incomplete successful results and failed results with a premium', async () => {
  for (const invalid of [
    { ...saved, benefits: [] },
    { ...saved, benefits: [{ ...saved.benefits[0], annualRate: 1 }] },
    { ...saved, benefits: [{ ...saved.benefits[0], annualRate: '1e-4' }] },
    { ...saved, results: [saved.results[0], { ...saved.results[1], annualGbp: 0 }] },
  ]) {
    const client = formulaClient(vi.fn().mockResolvedValue(invalid))
    await expect(client.fetchBatch(id, 'batch', signal)).rejects.toThrow()
  }
})
