import { Paper, Stack, Typography } from '@mui/material'
import { AssessmentOutcome, type Submission } from '../api/disclosures'
import { expiryTime } from '../state/savedQuotes'

const outcomes: Record<AssessmentOutcome, string> = {
  [AssessmentOutcome.Standard]: 'Standard',
  [AssessmentOutcome.Rated]: 'Rated',
  [AssessmentOutcome.Excluded]: 'Excluded',
  [AssessmentOutcome.EvidenceRequired]: 'Evidence required',
  [AssessmentOutcome.Referred]: 'Referred',
  [AssessmentOutcome.Postponed]: 'Postponed',
  [AssessmentOutcome.Declined]: 'Declined',
}
export function DisclosureHistory({ rows }: { rows: Submission[] }) {
  if (!rows.length) return null
  return (
    <Stack spacing={1}>
      <Typography variant="h3">Submission history</Typography>
      {[...rows]
        .sort((a, b) => b.number - a.number)
        .map((row) => (
          <Stack component={Paper} variant="outlined" key={row.number} spacing={1} sx={{ p: 2 }}>
            <Typography fontWeight={700}>
              Submission {row.number} · {expiryTime(new Date(row.submittedAt))} UK time
            </Typography>
            {row.assessments.map((item) => (
              <Typography key={item.life}>
                Life {item.life} · {item.manualReview ? 'Manual review required · Rule result ' : ''}
                {outcomes[item.outcome]}
              </Typography>
            ))}
          </Stack>
        ))}
    </Stack>
  )
}
