import { Alert, Box, Paper, Stack, Typography } from '@mui/material'
import type { RateSummary, Result, RateError } from '../api/rates'
import { formatDate } from '../utils/productForm'
import type { PublicationClient } from '../api/publicationClient'
import { SubmitPublication } from './SubmitPublication'
const previewIssueLimit = 20
function issueText({ code, row, key }: RateError) {
  const prefix = row ? 'Row ' + String(row) + ' · ' : ''
  const label = code.replace(/([a-z])([A-Z])/g, '$1 $2')
  if (!key) return prefix + label
  const lives = [key.firstLife, key.secondLife].flatMap((life) =>
    life ? [String(life.age) + (life.smoker ? ' smoker' : ' non-smoker')] : [],
  )
  return [
    prefix + label,
    lives.join(' + '),
    String(key.termYears) + ' years',
    key.benefitCode,
    key.coverBand,
  ].join(' · ')
}
export function RateResults({ result }: { result: Result }) {
  const issues = [...new Set(result.errors.slice(0, previewIssueLimit).map(issueText))]
  return issues.length ? (
    <Alert severity="error">
      {result.errors.length} issues found. Correct the file or configuration and preview again.
      <Box component="ul" sx={{ pl: 2 }}>
        {issues.map((issue) => (
          <li key={issue}>{issue}</li>
        ))}
      </Box>
      {result.errors.length > previewIssueLimit && <>Showing the first {previewIssueLimit} issues.</>}
    </Alert>
  ) : (
    <Alert severity="success" role="status">
      {result.rateVersionId ? 'Draft saved' : 'Preview passed'} · {result.rowCount} rates
    </Alert>
  )
}
type HistoryProps = {
  rates: RateSummary[]
  publications?: PublicationClient
  submitted: (id: string) => void
}
export function RateHistory({ rates, publications, submitted }: HistoryProps) {
  return (
    <Stack spacing={2}>
      <Typography variant="h2">Rate versions</Typography>
      {!rates.length && <Typography>No rate versions yet.</Typography>}
      {rates.map((rate) => (
        <Stack key={rate.rateVersionId} component={Paper} sx={{ p: 2, overflowWrap: 'anywhere' }} spacing={1}>
          <Typography fontWeight="bold" aria-live="polite">
            {rate.status} · {rate.rowCount} rates
          </Typography>
          <Typography>
            From {formatDate(rate.effectiveFrom)}
            {rate.effectiveTo ? ' until ' + formatDate(rate.effectiveTo) + ' (exclusive)' : ''}
          </Typography>
          <Typography color="text.secondary" variant="body2">
            Product version {rate.productVersionId}
          </Typography>
          <Typography color="text.secondary" variant="body2">
            Rate version {rate.rateVersionId}
          </Typography>
          {publications && (
            <SubmitPublication
              client={publications}
              kind="Rate"
              versionId={rate.rateVersionId}
              status={rate.status}
              onSubmitted={() => submitted(rate.rateVersionId)}
            />
          )}
        </Stack>
      ))}
    </Stack>
  )
}
