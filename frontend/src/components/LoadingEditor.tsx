import { Button, Paper, Stack, TextField, Typography } from '@mui/material'
import { LoadingBenefit as Benefit, LoadingKind, type Loading } from '../api/underwriting'
import { validNumber } from '../utils/formulaNumbers'
import type { QuoteInput } from '../api/quotes'
import { benefits, options, units } from '../state/underwritingLabels'
import { QuestionSelect } from './QuestionSelect'

export type DraftLoading = { id: number; benefit: string; kind: string; amount: string }
// Numeric(18,6) stores twelve integer digits. Fixed GBP amounts have pence precision.
const loadingScale = 6
const penceScale = 2
const exclusiveStorageLimit = 10 ** 12
export function validLoading(row: DraftLoading) {
  const scale = row.kind === String(LoadingKind.Fixed) ? penceScale : loadingScale
  const fraction = row.amount.split('.')[1] ?? ''
  return (
    validNumber(row.amount, 'factor') &&
    fraction.length <= scale &&
    Number(row.amount) < exclusiveStorageLimit
  )
}
export function newLoading(id: number): DraftLoading {
  return { id, benefit: String(Benefit.Life), kind: '', amount: '' }
}
export function toLoading(row: DraftLoading, life: number): Loading {
  return { life, benefit: Number(row.benefit), kind: Number(row.kind), amount: Number(row.amount) }
}

type Props = {
  illness: QuoteInput['criticalIllness']
  rows: DraftLoading[]
  change: (rows: DraftLoading[]) => void
}
export function LoadingEditor({ illness, rows, change }: Props) {
  const eligible = options(benefits).filter(
    ({ value }) =>
      value === String(Benefit.Life) ||
      (value === String(Benefit.Accelerated) && illness === 'CriticalIllnessAccelerated') ||
      (value === String(Benefit.Additional) && illness === 'CriticalIllnessAdditional'),
  )
  const update = (row: DraftLoading) => change(rows.map((r) => (r.id === row.id ? row : r)))
  return (
    <>
      {rows.map((row, index) => {
        const invalid = row.amount !== '' && !validLoading(row)
        return (
          <Stack key={row.id} component={Paper} variant="outlined" sx={{ p: 2 }} spacing={2}>
            <Typography fontWeight={700}>Loading {index + 1}</Typography>
            <QuestionSelect
              required
              label="Benefit"
              options={eligible}
              value={row.benefit}
              change={(benefit) => update({ ...row, benefit })}
            />
            <QuestionSelect
              required
              label="Loading type"
              options={options(units)}
              value={row.kind}
              change={(kind) => update({ ...row, kind })}
            />
            <TextField
              required
              label="Loading amount"
              value={row.amount}
              onChange={(e) => update({ ...row, amount: e.target.value })}
              slotProps={{ htmlInput: { inputMode: 'decimal', pattern: '[0-9]+(\\.[0-9]+)?' } }}
              error={invalid}
              helperText={
                invalid
                  ? 'Enter an exact positive amount with up to two decimals for fixed sums or six for rates.'
                  : undefined
              }
            />
            {rows.length > 1 && (
              <Button onClick={() => change(rows.filter((r) => r.id !== row.id))}>
                Remove loading {index + 1}
              </Button>
            )}
          </Stack>
        )
      })}
      <Button onClick={() => change([...rows, newLoading(Math.max(...rows.map((row) => row.id)) + 1)])}>
        Add loading
      </Button>
    </>
  )
}
