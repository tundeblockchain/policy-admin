import { validPage, type RateFilters } from './rateReview'
import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'

const rowsPerPage = 50
const noPreviousRate = '00000000-0000-0000-0000-000000000000'
type Selection = { page: number } | { previousRateVersionId: string | null }
function route(id: string, filters: RateFilters, selection: Selection) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(filters)) if (value) params.set(key, value)
  if ('page' in selection) {
    params.set('page', String(selection.page))
    params.set('pageSize', String(rowsPerPage))
  } else params.set('expectedPreviousRateVersionId', selection.previousRateVersionId ?? noPreviousRate)
  const suffix = 'page' in selection ? '' : '/export'
  return 'publications/' + encodeURIComponent(id) + '/rates' + suffix + '?' + params.toString()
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
      const result = await request(route(id, filters, { page }), signal)
      if (!validPage(result, rateVersionId, page)) throw new Error('Invalid rate comparison')
      return result
    },
    async exportRates(
      id: string,
      filters: RateFilters,
      previousRateVersionId: string | null,
      signal: AbortSignal,
    ) {
      try {
        const file = await request(route(id, filters, { previousRateVersionId }), signal, undefined, 'csv')
        if (!(file instanceof Blob) || !file.size) throw new Error('Invalid download')
        return file
      } catch (error) {
        if (error instanceof ConfigurationFailure && error.status === 409)
          throw new ConfigurationFailure(
            409,
            'The previous rate version changed. Refresh the comparison before downloading.',
          )
        throw error
      }
    },
  }
}
export type RateReviewClient = ReturnType<typeof rateReviewClient>
