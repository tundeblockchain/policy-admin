import { Button, Paper, Stack, Typography } from '@mui/material'
import { benefitNames, type Formula, type Batch } from '../api/formulas'
import { formatDate } from '../utils/productForm'
type Props = { formulas: Formula[]; batches: Batch[]; busy: boolean; open: (id: string) => void }
const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
export function FormulaHistory({ formulas, batches, busy, open }: Props) {
  return (
    <Stack spacing={2} sx={{ overflowWrap: 'anywhere' }}>
      <Typography variant="h2">Formula versions</Typography>
      {!formulas.length && <Typography>No saved formulas yet.</Typography>}
      {formulas.map((f) => (
        <Stack key={f.formulaVersionId} component={Paper} spacing={1} sx={{ p: 2 }}>
          <Typography variant="h3">
            {formatDate(f.dateModified)} · {f.changedBy}
          </Typography>
          <Typography variant="body2">{f.formulaVersionId}</Typography>
          <Typography>
            Policy fee {gbp.format(f.policyFeeGbp)} · Minimum {gbp.format(f.minimumAnnualGbp)} ·{' '}
            {f.rounding === 'ToEven' ? 'Half to even' : 'Half away from zero'}
          </Typography>
          {f.benefits.map((b) => (
            <Typography key={b.benefitCode}>
              <strong>{benefitNames[b.benefitCode]}</strong> × {b.rateMultiplier} · Medical{' '}
              {b.medicalLoadingPercent}% · Occupational {b.occupationalLoadingPercent}% · Fee{' '}
              {gbp.format(b.annualFeeGbp)} · Minimum {gbp.format(b.minimumAnnualGbp)}
            </Typography>
          ))}
        </Stack>
      ))}
      <Typography variant="h2">Previous comparisons</Typography>
      {!batches.length && <Typography>No saved comparisons yet.</Typography>}
      {batches.map((b) => (
        <Stack key={b.batchId} component={Paper} sx={{ p: 2 }}>
          <Typography>
            {formatDate(b.dateModified)} · {b.changedBy} · {b.batchId}
          </Typography>
          <Button disabled={busy} onClick={() => open(b.batchId)} sx={{ alignSelf: 'start' }}>
            View comparison
          </Button>
        </Stack>
      ))}
    </Stack>
  )
}
