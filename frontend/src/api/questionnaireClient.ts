import type { ConfigurationRequest } from './configurationRequest'
import type { Save, Answer } from './questionnaires'
import { validCatalogue, validPreview } from './questionnaireChecks'
import { productClient } from './productClient'

function path(id: string) {
  return 'questionnaires/' + encodeURIComponent(id)
}

export function questionnaireClient(request: ConfigurationRequest) {
  return {
    fetchProducts: productClient(request).fetchCatalog,
    async fetchCatalogue(product: string, signal: AbortSignal, change?: Save) {
      const response = await request(
        path(product) + (change?.section ?? ''),
        signal,
        JSON.stringify(change?.body),
      )
      if (!validCatalogue(response, product)) throw new Error('Invalid questionnaire catalogue')
      return response
    },
    async preview(product: string, questionnaireVersionId: string, answers: Answer[], signal: AbortSignal) {
      const response = await request(
        path(product) + '/preview',
        signal,
        JSON.stringify({ questionnaireVersionId, answers }),
      )
      if (!validPreview(response)) throw new Error('Invalid questionnaire preview')
      return response
    },
  }
}
export type QuestionnaireClient = ReturnType<typeof questionnaireClient>
