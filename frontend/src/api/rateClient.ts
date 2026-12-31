import type { ConfigurationRequest } from './configurationRequest'
import { productClient } from './productClient'
import { result, summary, type Upload } from './rates'
const path = 'rate-imports'
export function rateClient(request: ConfigurationRequest) {
  return {
    async fetchRates(this: void, signal: AbortSignal) {
      const [catalog, rates] = await Promise.all([
        productClient(request).fetchCatalog(signal),
        request(path, signal),
      ])
      if (!Array.isArray(rates) || !rates.every(summary)) throw new Error('Invalid rates')
      return { versions: catalog.versions, rates }
    },
    async importRates(upload: Upload, save: boolean, signal: AbortSignal) {
      const body = new FormData()
      body.set('file', upload.file)
      body.set('productVersionId', upload.productVersionId)
      body.set('effectiveFrom', upload.effectiveFrom)
      if (upload.effectiveTo) body.set('effectiveTo', upload.effectiveTo)
      const response = await request(save ? path : path + '/preview', signal, body)
      if (!result(response, save)) throw new Error('Invalid import result')
      return response
    },
  }
}
export type RateClient = ReturnType<typeof rateClient>
