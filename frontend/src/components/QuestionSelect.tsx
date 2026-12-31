import { TextField } from '@mui/material'
type Option = string | { value: string; label: string }
type Props = {
  label: string
  options: readonly Option[]
  value: string
  change: (next: string) => void
  empty?: string
  required?: boolean
}
export function QuestionSelect({ label, options, value, change, empty = 'Select', required }: Props) {
  return (
    <TextField
      fullWidth
      select
      label={label}
      value={value}
      required={required}
      slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
      onChange={(event) => change(event.target.value)}
    >
      <option value="">{empty}</option>
      {options.map((item) => {
        const option = typeof item === 'string' ? { value: item, label: item } : item
        return (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        )
      })}
    </TextField>
  )
}
export function choices(field?: { kind: string; options: string[] }) {
  if (field?.kind === 'YesNo') return ['Yes', 'No']
  return field?.options ?? []
}
