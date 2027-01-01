import { Box, Stack, Typography } from '@mui/material'
import { benefitNames, type Formula } from '../api/formulas'
import type { ReviewFormula } from '../api/formulaPublicationClient'

const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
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

export function FormulaValues({ formula: f }: { formula: Formula | ReviewFormula }) {
  return (
    <>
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
    </>
  )
}
