import { Box, Button, Paper, Stack, Typography } from '@mui/material'
import { benefitNames, type Formula, type Batch } from '../api/formulas'
import { formatDate } from '../utils/productForm'

type Props = { formulas: Formula[]; batches: Batch[]; busy: boolean; open: (id: string) => void }
const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })

function HistoryHeading({ date, reference }: { date: string; reference: string }) {
  return (
    <Stack
      direction={{ xs: 'column', md: 'row' }}
      sx={{ justifyContent: 'space-between', gap: 0.5, alignItems: { md: 'center' } }}
    >
      <Typography component="h3" variant="subtitle1" sx={{ fontWeight: 700 }}>
        {formatDate(date)}
      </Typography>
      <Typography variant="caption" color="text.secondary">
        {reference}
      </Typography>
    </Stack>
  )
}

function Values({ entries }: { entries: [string, string][] }) {
  return (
    <Box
      component="dl"
      sx={{
        m: 0,
        display: 'grid',
        gap: 1.5,
        gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 8rem), 1fr))',
      }}
    >
      {entries.map(([label, value]) => (
        <Box key={label}>
          <Typography component="dt" variant="body2" color="text.secondary">
            {label}
          </Typography>
          <Typography
            component="dd"
            variant="body2"
            sx={{ m: 0, fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}
          >
            {value}
          </Typography>
        </Box>
      ))}
    </Box>
  )
}

export function FormulaHistory({ formulas, batches, busy, open }: Props) {
  return (
    <Stack spacing={2} sx={{ overflowWrap: 'anywhere' }}>
      <Typography variant="h2">Formula versions</Typography>
      {!formulas.length && <Typography>No saved formulas yet.</Typography>}
      {formulas.map((f) => (
        <Stack key={f.formulaVersionId} component={Paper} spacing={2} sx={{ p: 2 }}>
          <HistoryHeading date={f.dateModified} reference={f.formulaVersionId} />
          <Box sx={{ bgcolor: 'background.default', borderRadius: 1, p: 1.5 }}>
            <Values
              entries={[
                ['Policy fee', gbp.format(f.policyFeeGbp)],
                ['Annual minimum', gbp.format(f.minimumAnnualGbp)],
                ['Rounding', f.rounding === 'ToEven' ? 'Half to even' : 'Half away from zero'],
              ]}
            />
          </Box>
          {f.benefits.map((b) => (
            <Stack key={b.benefitCode} spacing={1} sx={{ px: 1.5 }}>
              <Typography component="h4" variant="subtitle2" color="primary.main" sx={{ fontWeight: 700 }}>
                {benefitNames[b.benefitCode]}
              </Typography>
              <Values
                entries={[
                  ['Rate multiplier', '× ' + b.rateMultiplier],
                  ['Medical loading', b.medicalLoadingPercent + '%'],
                  ['Occupational loading', b.occupationalLoadingPercent + '%'],
                  ['Annual fee', gbp.format(b.annualFeeGbp)],
                  ['Annual minimum', gbp.format(b.minimumAnnualGbp)],
                ]}
              />
            </Stack>
          ))}
        </Stack>
      ))}
      <Typography variant="h2">Previous comparisons</Typography>
      {!batches.length && <Typography>No saved comparisons yet.</Typography>}
      {batches.map((b) => (
        <Stack key={b.batchId} component={Paper} sx={{ p: 2 }}>
          <HistoryHeading date={b.dateModified} reference={b.batchId} />
          <Button disabled={busy} onClick={() => open(b.batchId)} sx={{ alignSelf: 'start' }}>
            View comparison
          </Button>
        </Stack>
      ))}
    </Stack>
  )
}
