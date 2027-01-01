import { useCallback, useState } from 'react'

import type { QuestionnaireClient } from '../api/questionnaireClient'
import { outcomeLabels, type Save } from '../api/questionnaires'
import { useConfiguration } from './useConfiguration'

// Another administrator may have saved a version since this catalogue was loaded.
function onlyNew<T>(items: T[], existing: T[], key: keyof T) {
  const current = new Set(existing.map((item) => item[key]))
  const added = items.filter((item) => !current.has(item[key]))
  return added.length === 1 ? added[0] : undefined
}
export function useQuestionnaire(client: QuestionnaireClient, product: string) {
  const load = useCallback((signal: AbortSignal) => client.fetchCatalogue(product, signal), [client, product])
  const { mount, retry, data, setData, busy, run, failure, reload, setFailure } = useConfiguration(load)
  const [mode, edit] = useState<'fields' | 'rules' | null>(null)
  const [questionnaireId, select] = useState('')
  const [ruleId, choose] = useState('')
  const [message, announce] = useState('')
  const questionnaire = data?.questionnaires.find((q) => q.questionnaireVersionId === questionnaireId)
  const versions = data?.rules.filter((r) => r.questionnaireVersionId === questionnaireId) ?? []
  const rules = versions.find((r) => r.ruleVersionId === ruleId)
  function reset() {
    announce('')
    edit(null)
    setFailure(undefined)
  }
  function save(change: Save) {
    announce('')
    void run(
      (signal) => client.fetchCatalogue(product, signal, change),
      (next) => {
        setData(next)
        edit(null)
        if (change.section === '') {
          const added = onlyNew(next.questionnaires, data?.questionnaires ?? [], 'questionnaireVersionId')
          select(added?.questionnaireVersionId ?? '')
          choose('')
          announce('Questionnaire saved.')
        } else if (change.section === '/rules') {
          const added = onlyNew(next.rules, data?.rules ?? [], 'ruleVersionId')
          choose(added?.ruleVersionId ?? '')
          announce('Rules saved.')
        } else {
          const result = onlyNew(next.simulations, data?.simulations ?? [], 'simulationId')
          announce(
            result ? 'Simulation saved · ' + outcomeLabels[result.outcome] : 'Review simulation history.',
          )
        }
      },
    )
  }
  return {
    mount,
    retry,
    data,
    busy,
    failure,
    reload,
    mode,
    edit,
    questionnaireId,
    select,
    ruleId,
    choose,
    message,
    questionnaire,
    versions,
    rules,
    reset,
    save,
  }
}
