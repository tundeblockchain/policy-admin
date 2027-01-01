import { Paper, Stack, Typography } from '@mui/material'
import type { ApplicationSummary } from '../api/applicationClient'
import { expiryTime, pounds } from '../state/savedQuotes'
import { gradients } from '../styles/theme'
import { formatDate } from '../utils/productForm'

export function ApplicationDetails({ summary }: { summary: ApplicationSummary }) {
  const expiry = new Date(summary.expiresAt)
  const expired = expiry.getTime() <= Date.now()
  return (
    <Stack spacing={2} sx={{ overflowWrap: 'anywhere' }}>
      <Stack component={Paper} spacing={1} sx={{ p: 2, background: gradients.welcome, color: 'white' }}>
        <Typography role="status" fontWeight={700}>
          {expired ? 'Expired' : 'Source quote'} · {summary.quoteReference}
        </Typography>
        <Typography variant="h3">{pounds(summary.lifeCoverGbp)} life cover</Typography>
        <Typography>
          {pounds(summary.annualGbp)} annually · {summary.frequency} payments
        </Typography>
        <Typography>
          {summary.termYears} years from {formatDate(summary.proposedStartDate)}
        </Typography>
      </Stack>
      <Typography>Application expiry · {expiryTime(expiry)} UK time</Typography>
      <Typography variant="h3">Lives assured</Typography>
      <Stack spacing={1} direction={{ xs: 'column', sm: 'row' }}>
        {summary.customerReferences.map((reference, index) => (
          <Stack key={reference} component={Paper} variant="outlined" sx={{ p: 2, flex: 1 }}>
            <Typography color="text.secondary">{index === 0 ? 'First life' : 'Second life'}</Typography>
            <Typography fontWeight={700}>{reference}</Typography>
          </Stack>
        ))}
      </Stack>
      <Typography color="text.secondary">
        {expired
          ? 'This application has expired and is read-only.'
          : 'Each life requires separate disclosures. Underwriting assesses each life at submission.'}
      </Typography>
    </Stack>
  )
}
