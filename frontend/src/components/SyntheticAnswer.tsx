import { Checkbox, FormControlLabel, FormLabel, Stack, TextField } from '@mui/material'
import type { Field } from '../api/questionnaires'
import { QuestionSelect, choices } from './QuestionSelect'

type Props = {
  field: Field
  occurrence: number
  values: string[]
  change: (values: string[], immediate: boolean) => void
}
export function SyntheticAnswer({ field, occurrence, values, change }: Props) {
  const label =
    field.label + (occurrence ? ' · ' + String(occurrence) : '') + (field.required ? ' (required)' : '')
  const options = choices(field)
  if (field.kind === 'MultipleChoice')
    return (
      <Stack component="fieldset">
        <FormLabel component="legend">{label}</FormLabel>
        {options.map((value) => (
          <FormControlLabel
            key={value}
            label={value}
            control={
              <Checkbox
                checked={values.includes(value)}
                onChange={(e) =>
                  change(
                    e.target.checked ? [...values, value] : values.filter((item) => item !== value),
                    true,
                  )
                }
              />
            }
          />
        ))}
      </Stack>
    )
  if (options.length)
    return (
      <QuestionSelect
        options={options}
        value={values[0] ?? ''}
        label={label}
        change={(value) => change(value ? [value] : [], true)}
      />
    )
  const hints: Partial<Record<Field['kind'], string>> = {
    RepeatableGroup: 'Enter the number of records, then update preview.',
    Attachment: 'Use a fictional attachment UUID.',
    Currency: 'Amount in pounds, e.g. 50.25',
  }
  return (
    <TextField
      fullWidth
      label={label}
      value={values[0] ?? ''}
      helperText={hints[field.kind]}
      type={field.kind === 'Date' ? 'date' : 'text'}
      slotProps={{ inputLabel: { shrink: true } }}
      onChange={(event) => change(event.target.value ? [event.target.value] : [], false)}
    />
  )
}
