import { useState } from 'react'
import { Box, Button, Paper, Stack, Typography } from '@mui/material'
import { benefitNames, type FormulaInput, type Term } from '../api/formulas'
import { FormulaSelect, NumericField, fieldGrid } from './FormulaFields'
import { focusHeading } from '../utils/focusHeading'

type Props = { defaults: FormulaInput; busy: boolean; save: (v: FormulaInput) => void }
const fields = {
  rateMultiplier: ['Rate multiplier', 'factor'],
  medicalLoadingPercent: ['Medical loading (%)', 'percent'],
  occupationalLoadingPercent: ['Occupational loading (%)', 'percent'],
  annualFeeGbp: ['Annual fee (£)', 'money'],
  minimumAnnualGbp: ['Minimum annual premium (£)', 'money'],
} as const
type Values = Record<keyof typeof fields, string>
const fieldKeys = Object.keys(fields).filter((key): key is keyof Values => Object.hasOwn(fields, key))
function initial(term: Term) {
  return {
    benefitCode: term.benefitCode,
    rateMultiplier: String(term.rateMultiplier),
    medicalLoadingPercent: String(term.medicalLoadingPercent),
    occupationalLoadingPercent: String(term.occupationalLoadingPercent),
    annualFeeGbp: String(term.annualFeeGbp),
    minimumAnnualGbp: String(term.minimumAnnualGbp),
  }
}
export function FormulaEditor({ defaults, busy, save }: Props) {
  const [fee, setFee] = useState(String(defaults.policyFeeGbp))
  const [minimum, setMinimum] = useState(String(defaults.minimumAnnualGbp))
  const [rounding, setRounding] = useState(defaults.rounding)
  const [terms, setTerms] = useState(() => defaults.benefits.map(initial))
  function update(index: number, key: keyof Values, value: string) {
    setTerms(terms.map((term, i) => (index === i ? { ...term, [key]: value } : term)))
  }
  function submit() {
    save({
      productVersionId: defaults.productVersionId,
      policyFeeGbp: Number(fee),
      minimumAnnualGbp: Number(minimum),
      rounding,
      benefits: terms.map((term) => ({
        benefitCode: term.benefitCode,
        rateMultiplier: Number(term.rateMultiplier),
        medicalLoadingPercent: Number(term.medicalLoadingPercent),
        occupationalLoadingPercent: Number(term.occupationalLoadingPercent),
        annualFeeGbp: Number(term.annualFeeGbp),
        minimumAnnualGbp: Number(term.minimumAnnualGbp),
      })),
    })
  }
  return (
    <Paper sx={{ p: 3 }}>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          const invalid = event.currentTarget.querySelector<HTMLInputElement>('input[aria-invalid="true"]')
          if (invalid) return invalid.focus()
          submit()
        }}
      >
        <Stack component="fieldset" disabled={busy} sx={{ p: 0, m: 0, border: 0, minWidth: 0 }} spacing={3}>
          <Typography variant="h2" tabIndex={-1} ref={focusHeading}>
            New formula
          </Typography>
          <Typography>
            Set factors per benefit. The simulator applies policy fees and minimums before rounding.
            Commission is separate.
          </Typography>
          <Box sx={fieldGrid}>
            <NumericField kind="money" label="Policy fee (£)" value={fee} change={setFee} />
            <NumericField kind="money" label="Policy minimum (£)" value={minimum} change={setMinimum} />
            <FormulaSelect
              label="Midpoint rounding"
              value={rounding}
              options={[
                ['AwayFromZero', 'Half away from zero'],
                ['ToEven', 'Half to even'],
              ]}
              change={(v) => {
                if (v === 'AwayFromZero' || v === 'ToEven') setRounding(v)
              }}
            />
          </Box>
          {terms.map((term, i) => (
            <Box key={term.benefitCode} component="fieldset" sx={{ border: 0, p: 0, minWidth: 0, m: 0 }}>
              <Typography variant="h3" component="legend" sx={{ mb: 2 }}>
                {benefitNames[term.benefitCode]}
              </Typography>
              <Box sx={fieldGrid}>
                {fieldKeys.map((key) => (
                  <NumericField
                    key={key}
                    label={fields[key][0]}
                    kind={fields[key][1]}
                    value={term[key]}
                    change={(v) => update(i, key, v)}
                  />
                ))}
              </Box>
            </Box>
          ))}
          <Button variant="contained" type="submit" disabled={busy}>
            Save formula
          </Button>
        </Stack>
      </form>
    </Paper>
  )
}
