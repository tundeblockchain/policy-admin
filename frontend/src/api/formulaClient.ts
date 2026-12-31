import type { ConfigurationRequest } from './configurationRequest'
import { rateClient } from './rateClient'
import { settings, formula, batch, type FormulaInput, type BatchInput } from './formulas'
import { detail } from './simulationDetail'
const root = 'formulas'
const simulations = root + '/simulations'
const query = (id: string) => '?productVersionId=' + encodeURIComponent(id)
export function formulaClient(request: ConfigurationRequest) {
  return {
    fetchProducts: rateClient(request).fetchRates,
    async fetchLibrary(id: string, signal: AbortSignal) {
      const q = query(id)
      const [defaults, formulas, batches] = await Promise.all([
        request(root + '/defaults' + q, signal),
        request(root + q, signal),
        request(simulations + q, signal),
      ])
      if (
        !settings(defaults, id) ||
        !('maxScenarios' in defaults) ||
        typeof defaults.maxScenarios !== 'number' ||
        !Number.isSafeInteger(defaults.maxScenarios) ||
        defaults.maxScenarios < 1 ||
        !Array.isArray(formulas) ||
        !formulas.every((v) => formula(v, id)) ||
        !Array.isArray(batches) ||
        !batches.every((v) => batch(v, id))
      )
        throw Error('Invalid formula library')
      return { defaults, formulas, batches, maxScenarios: defaults.maxScenarios }
    },
    async saveFormula(input: FormulaInput, signal: AbortSignal) {
      const value = await request(root, signal, JSON.stringify(input))
      if (!formula(value, input.productVersionId)) throw Error('Invalid formula')
      return value
    },
    async compare(input: BatchInput, signal: AbortSignal) {
      const value = await request(simulations, signal, JSON.stringify(input))
      if (
        !detail(value, input.productVersionId) ||
        value.scenarios.length !== input.scenarios.length ||
        value.batch.currentFormulaVersionId !== input.currentFormulaVersionId ||
        value.batch.currentRateVersionId !== input.currentRateVersionId ||
        value.batch.proposedFormulaVersionId !== input.proposedFormulaVersionId ||
        value.batch.proposedRateVersionId !== input.proposedRateVersionId
      )
        throw Error('Invalid comparison')
      return value
    },
    async fetchBatch(id: string, batchId: string, signal: AbortSignal) {
      const value = await request(simulations + '/' + encodeURIComponent(batchId) + query(id), signal)
      if (!detail(value, id) || value.batch.batchId !== batchId) throw Error('Invalid saved batch')
      return value
    },
  }
}
export type FormulaClient = ReturnType<typeof formulaClient>
