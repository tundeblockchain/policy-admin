import { Box, Stack, TextField, Typography } from '@mui/material'
import { benefitNames } from '../api/formulas'
import type { CustomerClient } from '../api/customerClient'
import { blankLife, type QuoteForm } from '../state/quoteForm'
import { fieldGrid, FormulaSelect, NumericField } from './FormulaFields'
import { QuoteLife } from './QuoteLife'

type Props = { values: QuoteForm; change: (values: QuoteForm) => void; customers?: CustomerClient }
export function QuoteFields({ values, change, customers }: Props) {
  const set = (key: Exclude<keyof QuoteForm, 'first' | 'second'>) => (value: string) =>
    change({ ...values, [key]: value })
  const joint = values.basis === 'Joint'
  return (
    <Stack spacing={2.5}>
      <Typography variant="h2">Policy details</Typography>
      <Box sx={fieldGrid}>
        <FormulaSelect
          label="Cover basis"
          value={values.basis}
          options={[
            ['Single', 'Single life'],
            ['Joint', 'Joint life, first death'],
          ]}
          change={(basis) => change({ ...values, basis, second: blankLife })}
        />
        <TextField
          required
          type="date"
          label="Proposed start date"
          value={values.start}
          slotProps={{ inputLabel: { shrink: true } }}
          onChange={(e) => set('start')(e.target.value)}
        />
        <NumericField label="Term (years)" kind="term" value={values.term} change={set('term')} />
        <FormulaSelect
          label="Payment frequency"
          value={values.frequency}
          change={set('frequency')}
          options={[
            ['Monthly', 'Monthly'],
            ['Annual', 'Annual'],
          ]}
        />
      </Box>
      <Box sx={joint ? fieldGrid : undefined}>
        <QuoteLife
          label="First"
          customers={customers}
          value={values.first}
          exclude={values.second.customer?.relatedReference}
          change={(first) => change({ ...values, first })}
        />
        {joint && (
          <QuoteLife
            label="Second"
            customers={customers}
            value={values.second}
            exclude={values.first.customer?.relatedReference}
            change={(second) => change({ ...values, second })}
          />
        )}
      </Box>
      <Typography variant="h2">Benefits</Typography>
      <Box sx={fieldGrid}>
        <NumericField label="Life cover (£)" kind="cover" value={values.cover} change={set('cover')} />
        <FormulaSelect
          label="Critical illness"
          value={values.illness}
          change={(illness) => change({ ...values, illness, illnessCover: '' })}
          options={[
            ['None', 'None'],
            ['CriticalIllnessAccelerated', benefitNames.CriticalIllnessAccelerated],
            ['CriticalIllnessAdditional', benefitNames.CriticalIllnessAdditional],
          ]}
        />
        {values.illness !== 'None' && (
          <NumericField
            label="Critical illness cover (£)"
            kind="cover"
            value={values.illnessCover}
            change={set('illnessCover')}
          />
        )}
      </Box>
    </Stack>
  )
}
