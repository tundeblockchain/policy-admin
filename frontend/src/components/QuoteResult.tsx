import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { benefitNames } from '../api/formulas'
import type { Breakdown, Quote, QuoteInput } from '../api/quotes'
import { gradients } from '../styles/theme'
import { focusHeading } from '../utils/focusHeading'
import { formatDate } from '../utils/productForm'

const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
function QuoteBreakdown({ data }: { data: Breakdown }) {
  return (
    <Stack component={Paper} spacing={2} sx={{ p: 3 }}>
      <Typography variant="h2">Premium breakdown</Typography>
      {data.benefits.map((line) => (
        <Stack
          key={line.benefitCode}
          spacing={0.5}
          sx={{ bgcolor: 'background.default', p: 2, borderRadius: 1 }}
        >
          <Typography component="h3" variant="subtitle1" fontWeight={700}>
            {benefitNames[line.benefitCode]} · {gbp.format(line.totalGbp)}
          </Typography>
          <Typography>
            Band {line.coverBand} · {gbp.format(line.coverGbp)} at {line.annualRate} per £1,000
          </Typography>
          <Typography>
            Base {gbp.format(line.baseGbp)} · Medical {gbp.format(line.medicalLoadingGbp)} · Occupational{' '}
            {gbp.format(line.occupationalLoadingGbp)}
          </Typography>
          <Typography>
            Fee {gbp.format(line.feeGbp)} · Minimum adjustment {gbp.format(line.minimumAdjustmentGbp)}
          </Typography>
        </Stack>
      ))}
      <Typography>
        Policy fee {gbp.format(data.policyFeeGbp)} · Minimum adjustment{' '}
        {gbp.format(data.policyMinimumAdjustmentGbp)}
      </Typography>
      <Typography variant="body2" color="text.secondary">
        Components are displayed to the nearest penny. The total uses full precision before rounding.
      </Typography>
    </Stack>
  )
}
type Props = { quote: Quote; input: QuoteInput; breakdown: boolean; reset?: () => void }
export function QuoteResult({ quote, input, breakdown, reset }: Props) {
  return (
    <Stack spacing={2} sx={{ overflowWrap: 'anywhere' }}>
      <Stack component={Paper} spacing={1} sx={{ p: 3, background: gradients.welcome, color: 'white' }}>
        <Typography variant="h2" ref={focusHeading} tabIndex={-1}>
          {quote.reference}
        </Typography>
        <Typography component="p" variant="h1">
          {gbp.format(quote.annualGbp)} annually
        </Typography>
        {input.frequency === 'Monthly' && (
          <>
            <Typography>Regular monthly payment · {gbp.format(quote.regularInstalmentGbp)}</Typography>
            <Typography>Final payment · {gbp.format(quote.lastInstalmentGbp)}</Typography>
          </>
        )}
      </Stack>
      <Stack component={Paper} spacing={1} sx={{ p: 3 }}>
        <Chip
          label={input.kind === 'Quick' ? 'Indicative quote' : 'Full quote'}
          color="primary"
          variant="outlined"
          sx={{ alignSelf: 'start' }}
        />
        <Typography>
          Level Term Assurance · {input.secondLife ? 'Joint life, first death' : 'Single life'}
        </Typography>
        <Typography>
          From {formatDate(input.proposedStartDate)} · {input.termYears} years · {input.frequency}
        </Typography>
        <Typography>Life cover · {gbp.format(input.lifeCoverGbp)}</Typography>
        {input.criticalIllness && input.criticalIllnessGbp !== undefined && (
          <Typography>
            {benefitNames[input.criticalIllness]} · {gbp.format(input.criticalIllnessGbp)}
          </Typography>
        )}
      </Stack>
      {breakdown && quote.breakdown && <QuoteBreakdown data={quote.breakdown} />}
      {reset && (
        <Button variant="outlined" onClick={reset} sx={{ alignSelf: 'start' }}>
          New quote
        </Button>
      )}
    </Stack>
  )
}
