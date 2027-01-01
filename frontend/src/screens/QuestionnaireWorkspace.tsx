import { outcomeLabels } from '../api/questionnaires'
import { useQuestionnaire } from '../state/useQuestionnaire'
import { questionnaireOption, ruleOption } from '../utils/questionnaireReferences'
import { Alert, Button, Stack, Paper, Typography } from '@mui/material'
import type { QuestionnaireClient } from '../api/questionnaireClient'
import type { QuestionnairePublicationClient } from '../api/questionnairePublicationClient'
import { QuestionnaireSubmission } from '../components/QuestionnaireSubmission'

import { QuestionSelect } from '../components/QuestionSelect'
import { FieldEditor } from '../components/FieldEditor'
import { RuleEditor } from '../components/RuleEditor'
import { QuestionPreview } from '../components/QuestionPreview'
import { SimulationHistory } from '../components/SimulationHistory'

export type WorkspaceProps = {
  client: QuestionnaireClient
  product: string
  approvals?: QuestionnairePublicationClient
  canSubmit?: boolean
}
export function QuestionnaireWorkspace({ client, product, approvals, canSubmit }: WorkspaceProps) {
  const {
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
  } = useQuestionnaire(client, product)
  function beginEdit(section: 'fields' | 'rules') {
    reset()
    edit(section)
  }
  return (
    <Stack ref={mount} key={retry} spacing={2}>
      {!data && !failure && <p role="status">Loading questionnaires…</p>}
      {message && (
        <Alert role="status" severity="success">
          {message}
        </Alert>
      )}
      {data && (
        <Paper sx={{ p: { xs: 2, md: 3 } }}>
          <Stack component="fieldset" disabled={busy} spacing={2} sx={{ border: 0, m: 0, p: 0, minWidth: 0 }}>
            {mode ? (
              <>
                <Button onClick={reset}>Cancel</Button>
                {mode === 'fields' ? (
                  <FieldEditor save={(fields) => save({ section: '', body: { fields } })} />
                ) : (
                  questionnaire && (
                    <RuleEditor
                      fields={questionnaire.fields}
                      save={(items) =>
                        save({
                          section: '/rules',
                          body: { questionnaireVersionId: questionnaireId, rules: items },
                        })
                      }
                    />
                  )
                )}
              </>
            ) : (
              <>
                <Button variant="contained" onClick={() => beginEdit('fields')}>
                  New questionnaire
                </Button>
                {data.questionnaires.length ? (
                  <QuestionSelect
                    label="Questionnaire version"
                    options={data.questionnaires.map(questionnaireOption)}
                    value={questionnaireId}
                    change={(id) => {
                      reset()
                      select(id)
                      choose('')
                    }}
                  />
                ) : (
                  <Typography>No questionnaires for this product.</Typography>
                )}
                {questionnaire && (
                  <>
                    <Button onClick={() => beginEdit('rules')}>New rule version</Button>
                    {versions.length > 0 && (
                      <QuestionSelect
                        label="Rule version"
                        options={versions.map(ruleOption)}
                        value={ruleId}
                        change={(id) => {
                          reset()
                          choose(id)
                        }}
                      />
                    )}
                    {rules?.rules.map((r) => (
                      <Typography key={r.code}>
                        {r.code} · {r.fieldCode} {r.operator} {r.operand} → {outcomeLabels[r.outcome]} ·{' '}
                        {r.reason}
                      </Typography>
                    ))}
                    {rules && approvals && (
                      <QuestionnaireSubmission
                        key={ruleId}
                        rules={rules}
                        client={approvals}
                        canSubmit={canSubmit}
                      />
                    )}
                    <QuestionPreview
                      key={questionnaireId + '-' + ruleId}
                      questionnaire={questionnaire}
                      product={product}
                      rules={ruleId}
                      client={client}
                      save={(body) => save({ section: '/simulations', body })}
                    />
                    {rules && (
                      <SimulationHistory items={data.simulations.filter((s) => s.ruleVersionId === ruleId)} />
                    )}
                  </>
                )}
              </>
            )}
          </Stack>
        </Paper>
      )}
      {failure && (
        <Alert severity="error" action={!data && <Button onClick={reload}>Retry</Button>}>
          {failure}
        </Alert>
      )}
    </Stack>
  )
}
