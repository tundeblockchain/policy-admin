import { useState } from 'react'
import { Box, Button, Paper, Stack, Typography } from '@mui/material'
import type { Version } from '../api/products'
import type { RateSummary } from '../api/rates'
import type { BatchInput, Formula } from '../api/formulas'
import { formatDate } from '../utils/productForm'
import { focusHeading } from '../utils/focusHeading'
import { newScenario, scenarioInput } from '../state/scenario'
import { FormulaSelect, fieldGrid } from './FormulaFields'
import { ScenarioFields } from './ScenarioFields'
import { reference } from '../utils/questionnaireReferences'

type Props = {
  maxScenarios: number
  product: Version
  rates: RateSummary[]
  formulas: Formula[]
  busy: boolean
  compare: (v: BatchInput) => void
}
export function ScenarioBatch({ product, rates, formulas, busy, compare, maxScenarios }: Props) {
  const [rows, setRows] = useState(() => [newScenario()])
  const [pair, setPair] = useState({
    currentFormulaVersionId: '',
    proposedFormulaVersionId: '',
    currentRateVersionId: '',
    proposedRateVersionId: '',
  })
  const set = (key: keyof typeof pair) => (value: string) => setPair({ ...pair, [key]: value })
  const choices: [string, string][] = formulas.map((f) => [
    f.formulaVersionId,
    formatDate(f.dateModified) + ' · ' + reference('FRM', f.formulaVersionId),
  ])
  const tables: [string, string][] = rates.map((r) => [
    r.rateVersionId,
    r.status + ' · ' + formatDate(r.effectiveFrom) + ' · ' + reference('RAT', r.rateVersionId),
  ])
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault()
        const invalid = event.currentTarget.querySelector<HTMLInputElement>('input[aria-invalid="true"]')
        if (invalid) return invalid.focus()
        compare({ ...pair, productVersionId: product.productVersionId, scenarios: rows.map(scenarioInput) })
      }}
    >
      <Stack spacing={3} component="fieldset" disabled={busy} sx={{ border: 0, p: 0, m: 0, minWidth: 0 }}>
        <Paper sx={{ p: 3 }}>
          <Typography variant="h2" tabIndex={-1} ref={focusHeading}>
            Compare premiums
          </Typography>
          <Typography sx={{ my: 2 }}>
            Choose the exact versions to test, regardless of effective dates. Enter fictional ages at last
            birthday on the proposed start date.
          </Typography>
          <Box sx={fieldGrid}>
            <FormulaSelect
              label="Current formula"
              value={pair.currentFormulaVersionId}
              options={choices}
              change={set('currentFormulaVersionId')}
            />
            <FormulaSelect
              label="Proposed formula"
              value={pair.proposedFormulaVersionId}
              options={choices}
              change={set('proposedFormulaVersionId')}
            />
            <FormulaSelect
              label="Current rates"
              value={pair.currentRateVersionId}
              options={tables}
              change={set('currentRateVersionId')}
            />
            <FormulaSelect
              label="Proposed rates"
              value={pair.proposedRateVersionId}
              options={tables}
              change={set('proposedRateVersionId')}
            />
          </Box>
        </Paper>
        {rows.map((row, i) => (
          <Paper key={row.key} sx={{ p: 3 }}>
            <ScenarioFields
              row={row}
              product={product}
              position={i + 1}
              update={(next) => setRows(rows.map((item) => (item.key === row.key ? next : item)))}
            />
            {rows.length > 1 && (
              <Button onClick={() => setRows(rows.filter((item) => item.key !== row.key))}>
                Remove scenario {i + 1}
              </Button>
            )}
          </Paper>
        ))}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
          <Button disabled={rows.length >= maxScenarios} onClick={() => setRows([...rows, newScenario()])}>
            Add scenario
          </Button>
          <Button variant="contained" type="submit" disabled={busy}>
            Run and save comparison
          </Button>
        </Stack>
      </Stack>
    </form>
  )
}
