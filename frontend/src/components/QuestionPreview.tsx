import { useCallback, useState } from 'react'
import { Alert, Button, Stack, TextField, Typography } from '@mui/material'
import type { Answer, Questionnaire, Trial, Visible } from '../api/questionnaires'
import type { QuestionnaireClient } from '../api/questionnaireClient'
import { useConfiguration } from '../state/useConfiguration'
import { SyntheticAnswer } from './SyntheticAnswer'

type Props = {
  client: QuestionnaireClient
  product: string
  questionnaire: Questionnaire
  rules: string
  save: (trial: Trial) => void
}
function matches(a: Visible, b: Visible) {
  return a.fieldCode === b.fieldCode && a.occurrence === b.occurrence
}
export function QuestionPreview({ client, product, questionnaire, rules, save }: Props) {
  const { questionnaireVersionId, fields } = questionnaire
  const load = useCallback(
    (signal: AbortSignal) => client.preview(product, questionnaireVersionId, [], signal),
    [client, product, questionnaireVersionId],
  )
  const { mount, retry, data, setData, busy, run, reload, failure } = useConfiguration(load)
  const [scenario, setScenario] = useState('')
  const [answers, setAnswers] = useState<Answer[]>([])
  const [dirty, setDirty] = useState(false)
  function refresh(current: Answer[]) {
    const counts = new Map(current.map((answer) => [answer.fieldCode, answer.values[0]]))
    const parents = new Map(fields.map((field) => [field.code, field.parentCode]))
    const submitted = current.filter((answer) => {
      const parent = parents.get(answer.fieldCode)
      if (!parent) return true
      const count = counts.get(parent) ?? '0'
      return /^\d+$/.test(count) && answer.occurrence <= Number(count)
    })
    void run(
      (signal) => client.preview(product, questionnaireVersionId, submitted, signal),
      (next) => {
        if (!next.visible.length && next.issues.length) {
          setData((previous) => (previous ? { ...previous, issues: next.issues } : next))
          setDirty(false)
          return
        }
        setData(next)
        const invalid = new Set(next.issues.map((issue) => issue.code))
        setAnswers(
          current.filter((answer) => {
            const parent = parents.get(answer.fieldCode)
            return (parent && invalid.has(parent)) || next.visible.some((v) => matches(answer, v))
          }),
        )
        setDirty(false)
      },
    )
  }
  function change(key: Visible, values: string[], immediate: boolean) {
    // A count can be empty while typing. Only the refreshed preview decides which rows remain.
    const next = answers.filter((a) => !matches(key, a))
    if (values.length) next.push({ ...key, values })
    setAnswers(next)
    setDirty(true)
    if (immediate) refresh(next)
  }
  return (
    <Stack ref={mount} key={retry} spacing={2}>
      <Typography variant="h3">Synthetic preview</Typography>
      {failure && (
        <Alert severity="error" action={!data && <Button onClick={reload}>Retry</Button>}>
          {failure}
        </Alert>
      )}
      {!data && !failure && <p role="status">Loading preview…</p>}
      {data && (
        <Stack component="fieldset" disabled={busy} spacing={2} sx={{ border: 0, p: 0, minWidth: 0 }}>
          {data.visible.map((key) => {
            const field = fields.find((f) => f.code === key.fieldCode)
            const values = answers.find((a) => matches(key, a))?.values ?? []
            return (
              field && (
                <SyntheticAnswer
                  key={JSON.stringify(key)}
                  field={field}
                  occurrence={key.occurrence}
                  values={values}
                  change={(v, immediate) => change(key, v, immediate)}
                />
              )
            )
          })}
          {dirty ? (
            <Typography>Update the preview to check answers and reveal follow-up questions.</Typography>
          ) : (
            !!data.issues.length && (
              <Alert severity="warning">
                {data.issues
                  .map((i) => [i.code, i.occurrence || null, i.kind].filter(Boolean).join(' '))
                  .join(' · ')}
              </Alert>
            )
          )}
          <Button onClick={() => refresh(answers)}>Update preview</Button>
          {rules && (
            <>
              <TextField
                label="Scenario name"
                value={scenario}
                onChange={(event) => setScenario(event.target.value)}
                required
              />
              <Button
                variant="contained"
                disabled={dirty || !!data.issues.length || !scenario.trim()}
                onClick={() =>
                  save({ questionnaireVersionId, ruleVersionId: rules, answers: data.answers, scenario })
                }
              >
                Run simulation
              </Button>
            </>
          )}
        </Stack>
      )}
    </Stack>
  )
}
