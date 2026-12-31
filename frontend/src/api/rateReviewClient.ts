import { validPage, type RateFilters } from './rateReview'
import type { ConfigurationRequest } from './configurationRequest'

const rowsPerPage = 50
function route(id: string, filters: RateFilters, page?: number) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(filters)) if (value) params.set(key, value)
  if (page !== undefined) {
    params.set('page', String(page))
    params.set('pageSize', String(rowsPerPage))
  }
  const query = params.size ? '?' + params.toString() : ''
  return 'publications/' + encodeURIComponent(id) + '/rates' + (page === undefined ? '/export' : '') + query
}
export function rateReviewClient(request: ConfigurationRequest) {
  return {
    async fetchPage(
      id: string,
      rateVersionId: string,
      filters: RateFilters,
      page: number,
      signal: AbortSignal,
    ) {
      const result = await request(route(id, filters, page), signal)
      if (!validPage(result, rateVersionId, page)) throw new Error('Invalid rate comparison')
      return result
    },
    async exportRates(id: string, filters: RateFilters, signal: AbortSignal) {
      const file = await request(route(id, filters), signal, undefined, 'csv')
      if (!(file instanceof Blob) || !file.size) throw new Error('Invalid download')
      return file
    },
  }
}
export type RateReviewClient = ReturnType<typeof rateReviewClient>
