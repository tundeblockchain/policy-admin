import { TextField } from '@mui/material'
import { validNumber, type NumericKind } from '../utils/formulaNumbers'

export const fieldGrid = {
  display: 'grid',
  gridTemplateColumns: { xs: '1fr', md: 'repeat(2,minmax(0,1fr))' },
  gap: 2,
}
type Field = { label: string; value: string; change: (v: string) => void }
type Numeric = Field & { kind: NumericKind }
export function NumericField({ label, value, change, kind }: Numeric) {
  const invalid = value !== '' && !validNumber(value, kind)
  const integer = kind === 'age' || kind === 'term'
  return (
    <TextField
      label={label}
      required
      value={value}
      onChange={(e) => change(e.target.value)}
      slotProps={{ htmlInput: { inputMode: integer ? 'numeric' : 'decimal' } }}
      error={invalid}
      helperText={
        invalid
          ? integer
            ? 'Enter a whole number in range.'
            : kind === 'money' || kind === 'cover'
              ? 'Enter an exact GBP amount in pounds and pence.'
              : 'Enter a representable decimal amount.'
          : undefined
      }
    />
  )
}
export function FormulaSelect({ label, value, change, options }: Field & { options: [string, string][] }) {
  return (
    <TextField
      required
      fullWidth
      select
      label={label}
      value={value}
      onChange={(e) => change(e.target.value)}
      slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
    >
      <option value="" disabled>
        Select…
      </option>
      {options.map(([key, title]) => (
        <option value={key} key={key}>
          {title}
        </option>
      ))}
    </TextField>
  )
}
