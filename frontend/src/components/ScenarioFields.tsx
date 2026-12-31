import { Box, Stack, TextField, Typography } from '@mui/material'
import type { Version } from '../api/products'
import { benefitNames } from '../api/formulas'
import type { ScenarioForm } from '../state/scenario'
import { FormulaSelect, NumericField, fieldGrid } from './FormulaFields'

type Props = { row: ScenarioForm; product: Version; update: (row: ScenarioForm) => void; position: number }
const smoking: [string, string][] = [
  ['yes', 'Smoker'],
  ['no', 'Non-smoker'],
]
export function ScenarioFields({ row, product, update, position }: Props) {
  const set = (key: keyof ScenarioForm) => (value: string) => update({ ...row, [key]: value })
  const bands: [string, string][] = product.coverBands.map((code) => [code, code])
  const basis: [string, string][] = []
  if (product.allowSingle) basis.push(['Single', 'Single life'])
  if (product.allowJointFirstDeath) basis.push(['Joint', 'Joint first death'])
  const illness: [string, string][] = [['None', 'None']]
  if (product.allowAccelerated)
    illness.push(['CriticalIllnessAccelerated', benefitNames.CriticalIllnessAccelerated])
  if (product.allowAdditional)
    illness.push(['CriticalIllnessAdditional', benefitNames.CriticalIllnessAdditional])
  return (
    <Stack component="fieldset" spacing={2} sx={{ p: 0, m: 0, border: 0, minWidth: 0 }}>
      <Typography component="legend" variant="h3">
        Scenario {position}
      </Typography>
      <Box sx={fieldGrid}>
        <TextField
          required
          type="date"
          label="Proposed start date"
          slotProps={{ inputLabel: { shrink: true } }}
          value={row.start}
          onChange={(e) => set('start')(e.target.value)}
        />
        <NumericField kind="term" label="Term (years)" value={row.term} change={set('term')} />
        <FormulaSelect
          label="Payment frequency"
          value={row.frequency}
          change={set('frequency')}
          options={[
            ['Annual', 'Annual'],
            ['Monthly', 'Monthly'],
          ]}
        />
        <FormulaSelect label="Cover basis" value={row.basis} change={set('basis')} options={basis} />
        <NumericField kind="age" label="First age at start" value={row.firstAge} change={set('firstAge')} />
        <FormulaSelect
          label="First smoking status"
          value={row.firstSmoker}
          change={set('firstSmoker')}
          options={smoking}
        />
        {row.basis === 'Joint' && (
          <>
            <NumericField
              kind="age"
              label="Second age at start"
              value={row.secondAge}
              change={set('secondAge')}
            />
            <FormulaSelect
              label="Second smoking status"
              value={row.secondSmoker}
              change={set('secondSmoker')}
              options={smoking}
            />
          </>
        )}
        <NumericField kind="cover" label="Life cover (£)" value={row.lifeCover} change={set('lifeCover')} />
        <FormulaSelect
          label="Life cover band"
          value={row.lifeBand}
          change={set('lifeBand')}
          options={bands}
        />
        {(product.allowAccelerated || product.allowAdditional) && (
          <FormulaSelect
            label="Critical illness"
            value={row.illness}
            change={set('illness')}
            options={illness}
          />
        )}
        {row.illness && row.illness !== 'None' && (
          <>
            <NumericField
              kind="cover"
              label="Illness cover (£)"
              value={row.illnessCover}
              change={set('illnessCover')}
            />
            <FormulaSelect
              label="Illness cover band"
              value={row.illnessBand}
              change={set('illnessBand')}
              options={bands}
            />
          </>
        )}
      </Box>
    </Stack>
  )
}
