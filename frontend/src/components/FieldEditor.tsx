import { Checkbox, FormControlLabel, TextField } from '@mui/material'
import { kinds, type Field } from '../api/questionnaires'
import { QuestionSelect, choices } from './QuestionSelect'
import { OrderedEditor } from './OrderedEditor'

const blank: Field = {
  code: '',
  label: '',
  kind: 'YesNo',
  position: 0,
  required: false,
  options: [],
  parentCode: null,
  visibleWhenCode: null,
  visibleWhenValue: null,
}
function options(fields: Field[]) {
  return [...new Set(fields.map((f) => f.code).filter(Boolean))]
}
export function FieldEditor({ save }: { save: (fields: Field[]) => void }) {
  return (
    <OrderedEditor
      label="Question"
      blank={blank}
      save={(fields) => save(fields.map((f) => ({ ...f, options: f.options.map((x) => x.trim()) })))}
      render={(field, change, earlier) => {
        const source = earlier.find((f) => f.code === field.visibleWhenCode)
        const values = choices(source)
        const siblings = earlier.filter((f) => !f.parentCode || f.parentCode === field.parentCode)
        const patch = (changes: Partial<Field>) => change({ ...field, ...changes })
        return (
          <>
            <TextField
              required
              label="Question code"
              value={field.code}
              onChange={(e) => patch({ code: e.target.value })}
            />
            <TextField
              required
              label="Question label"
              value={field.label}
              onChange={(e) => patch({ label: e.target.value })}
            />
            <QuestionSelect
              label="Answer type"
              required
              value={field.kind}
              options={kinds}
              change={(value) => {
                const kind = kinds.find((k) => k === value)
                if (kind)
                  patch({
                    kind,
                    options: [],
                    parentCode: null,
                    visibleWhenCode: null,
                    visibleWhenValue: null,
                  })
              }}
            />
            <FormControlLabel
              label="Required"
              control={
                <Checkbox checked={field.required} onChange={(e) => patch({ required: e.target.checked })} />
              }
            />
            {(field.kind === 'SingleChoice' || field.kind === 'MultipleChoice') && (
              <TextField
                required
                label="Options"
                helperText="Separate option codes with commas."
                value={field.options.join(',')}
                onChange={(e) => patch({ options: e.target.value.split(',') })}
              />
            )}
            {field.kind !== 'RepeatableGroup' && (
              <QuestionSelect
                label="Repeatable group"
                empty="None"
                value={field.parentCode ?? ''}
                options={options(earlier.filter((f) => f.kind === 'RepeatableGroup'))}
                change={(value) =>
                  patch({ parentCode: value || null, visibleWhenCode: null, visibleWhenValue: null })
                }
              />
            )}
            <QuestionSelect
              label="Show when"
              empty="Always visible"
              value={field.visibleWhenCode ?? ''}
              options={options(siblings)}
              change={(value) => patch({ visibleWhenCode: value || null, visibleWhenValue: null })}
            />
            {field.visibleWhenCode &&
              (values.length ? (
                <QuestionSelect
                  required
                  label="Answer equals"
                  options={values}
                  value={field.visibleWhenValue ?? ''}
                  change={(value) => patch({ visibleWhenValue: value || null })}
                />
              ) : (
                <TextField
                  required
                  label="Answer equals"
                  value={field.visibleWhenValue ?? ''}
                  onChange={(e) => patch({ visibleWhenValue: e.target.value })}
                />
              ))}
          </>
        )
      }}
    />
  )
}
