import type { ConfigurationRequest } from './configurationRequest'
import { catalog, version, type Draft } from './products'
const path = 'product-versions'
export function productClient(request: ConfigurationRequest) {
  return {
    async fetchCatalog(this: void, signal: AbortSignal) {
      const result = await request(path, signal)
      if (!catalog(result)) throw new Error('Invalid catalogue')
      return result
    },
    async saveDraft(draft: Draft, signal: AbortSignal) {
      const result = await request(path, signal, JSON.stringify(draft))
      if (!version(result)) throw new Error('Invalid version')
      return result
    },
  }
}
export type ProductClient = ReturnType<typeof productClient>
