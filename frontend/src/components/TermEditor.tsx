import { Stack, Typography, TextField } from '@mui/material'
import { LoadingBenefit as Benefit, TermKind, type Term } from '../api/underwriting'
import type { QuoteInput } from '../api/quotes'
import { benefits } from '../state/underwritingLabels'
import { QuestionSelect } from './QuestionSelect'

type Props = {
  life: number
  illness: QuoteInput['criticalIllness']
  terms: Term[]
  change: (terms: Term[]) => void
}
const maxWording = 500
export function TermEditor({ life, illness, terms, change }: Props) {
  const available = [Benefit.Life]
  if (illness === 'CriticalIllnessAdditional') available.push(Benefit.Additional)
  if (illness === 'CriticalIllnessAccelerated') available.push(Benefit.Accelerated)
  return (
    <>
      <Typography>
        Choose at least one change. Terms are shown to applicants. Keep internal notes in the decision reason.
      </Typography>
      {available.map((benefit) => {
        const label = benefits[benefit]
        const entry = terms.find((t) => t.benefit === benefit)
        const other = terms.filter((t) => t.benefit !== benefit)
        const options = [{ value: String(TermKind.Exclusion), label: 'Specific exclusion' }]
        if (benefit !== Benefit.Life)
          options.push({ value: String(TermKind.Remove), label: 'Remove cover for all lives' })
        return (
          <Stack spacing={2} key={benefit}>
            <QuestionSelect
              label={label + ' terms'}
              options={options}
              empty="Unchanged"
              value={entry ? String(entry.kind) : ''}
              change={(value) =>
                change(value ? [...other, { life, benefit, kind: Number(value), reason: '' }] : other)
              }
            />
            {entry && (
              <TextField
                required
                label={label + ' wording'}
                slotProps={{ htmlInput: { maxLength: maxWording } }}
                value={entry.reason}
                onChange={(e) => change([...other, { ...entry, reason: e.target.value }])}
              />
            )}
          </Stack>
        )
      })}
    </>
  )
}

export function Terms({ items }: { items?: Term[] | null }) {
  return items?.map((item) => (
    <Typography key={item.life + '-' + item.benefit}>
      {benefits[item.benefit]} ·{' '}
      {item.kind === TermKind.Remove ? 'Removed for all lives' : 'Life ' + item.life + ' exclusion'} ·{' '}
      {item.reason}
    </Typography>
  ))
}
