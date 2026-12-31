import { TextField, Typography } from '@mui/material'
import { operators, outcomes, type Field, type Rule } from '../api/questionnaires'
import { QuestionSelect, choices } from './QuestionSelect'
import { OrderedEditor } from './OrderedEditor'

const blank: Rule = {
  code: '',
  fieldCode: '',
  operator: 'Equal',
  outcome: 'Refer',
  operand: '',
  reason: '',
  position: 0,
}
export function RuleEditor({ fields, save }: { fields: Field[]; save: (rules: Rule[]) => void }) {
  return (
    <>
      <Typography>Decline takes priority over Refer, then Accept. No matches result in referral.</Typography>
      <OrderedEditor
        label="Rule"
        blank={blank}
        save={save}
        render={(rule, change) => {
          const field = fields.find((f) => f.code === rule.fieldCode)
          const values = choices(field)
          const ordered = field && ['Number', 'Currency', 'Date', 'RepeatableGroup'].includes(field.kind)
          const patch = (next: Partial<Rule>) => change({ ...rule, ...next })
          return (
            <>
              <TextField
                label="Rule code"
                required
                value={rule.code}
                onChange={(e) => patch({ code: e.target.value })}
              />
              <QuestionSelect
                label="Question"
                required
                value={rule.fieldCode}
                options={fields.map((f) => ({ label: f.label + ' · ' + f.code, value: f.code }))}
                change={(fieldCode) => patch({ fieldCode, operator: 'Equal', operand: '' })}
              />
              <QuestionSelect
                required
                label="Operator"
                options={ordered ? operators : ['Equal']}
                value={rule.operator}
                change={(value) => {
                  const operator = operators.find((k) => k === value)
                  if (operator) patch({ operator })
                }}
              />
              {values.length ? (
                <QuestionSelect
                  required
                  label="Compare with"
                  options={values}
                  value={rule.operand}
                  change={(operand) => patch({ operand })}
                />
              ) : (
                <TextField
                  label="Compare with"
                  required
                  value={rule.operand}
                  onChange={(e) => patch({ operand: e.target.value })}
                />
              )}
              <QuestionSelect
                label="Outcome"
                required
                options={outcomes}
                value={rule.outcome}
                change={(value) => {
                  const outcome = outcomes.find((k) => k === value)
                  if (outcome) patch({ outcome })
                }}
              />
              <TextField
                label="Reason"
                required
                value={rule.reason}
                onChange={(e) => patch({ reason: e.target.value })}
              />
            </>
          )
        }}
      />
    </>
  )
}
