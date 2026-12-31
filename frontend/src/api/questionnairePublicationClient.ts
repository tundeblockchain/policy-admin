import { ConfigurationFailure, type ConfigurationRequest } from './configurationRequest'
import { record, text } from './products'
import type { Decision } from './publicationClient'
import { validReview, type QuestionnairePublication } from './publications'
import { validCatalogue } from './questionnaireChecks'
import type { RuleSet } from './questionnaires'

const path = 'questionnaire-publications'
const statuses = ['Pending', 'Referred', 'Rejected', 'Withdrawn', 'Published']
type Pair = Pick<RuleSet, 'questionnaireVersionId' | 'ruleVersionId'>

function readReview(value: unknown): QuestionnairePublication {
  if (!record(value)) throw new Error('Invalid approval request')
  // Reuse the catalogue's linkage checks so the checker never reviews a mismatched pair.
  const { questionnaire, ruleVersion } = value
  const snapshot: unknown = { questionnaires: [questionnaire], rules: [ruleVersion], simulations: [] }
  if (
    !validReview(value) ||
    !statuses.includes(value.status) ||
    !record(questionnaire) ||
    !text(questionnaire.productVersionId) ||
    !validCatalogue(snapshot, questionnaire.productVersionId)
  )
    throw new Error('Invalid questionnaire or rule version')
  const [questions] = snapshot.questionnaires
  const [rules] = snapshot.rules
  if (!questions.fields.length) throw new Error('Incomplete version')
  return { ...value, kind: 'Questionnaire', questionnaire: questions, ruleVersion: rules }
}

export function questionnairePublicationClient(request: ConfigurationRequest) {
  async function write(route: string, body: unknown, signal: AbortSignal) {
    try {
      const result = await request(route, signal, JSON.stringify(body))
      if (result !== undefined) throw new Error('Invalid acknowledgement')
    } catch (error) {
      if (error instanceof ConfigurationFailure && error.status === 409)
        throw new ConfigurationFailure(
          409,
          'Refresh the questionnaire approvals and check the latest status.',
        )
      throw error
    }
  }
  return {
    async list(this: void, signal: AbortSignal) {
      const result = await request(path, signal)
      if (!Array.isArray(result)) throw new Error('Invalid questionnaire approvals')
      const rows = result.map(readReview)
      if (new Set(rows.map((row) => row.id)).size !== rows.length) throw new Error('Duplicate request')
      return rows
    },
    submit({ questionnaireVersionId, ruleVersionId }: Pair, signal: AbortSignal) {
      return write(path, { questionnaireVersionId, ruleVersionId }, signal)
    },
    decide({ id, action, revision, reason }: Decision, signal: AbortSignal) {
      return write(path + '/' + encodeURIComponent(id) + '/' + action, { revision, reason }, signal)
    },
  }
}
export type QuestionnairePublicationClient = ReturnType<typeof questionnairePublicationClient>
