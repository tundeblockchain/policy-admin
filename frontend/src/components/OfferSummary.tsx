import { Alert, Stack, Paper, Typography, Button } from '@mui/material'
import { WorkAction, type WorkSummary } from '../api/underwriting'
import { expiryTime, pounds } from '../state/savedQuotes'
import type { SelectWork } from '../state/underwritingLabels'
import { Terms } from './TermEditor'

export function OfferSummary({
  data,
  editing,
  select,
}: {
  data: WorkSummary
  editing: boolean
  select: SelectWork
}) {
  return (
    <>
      {data.annualGbp !== null && (data.expiresAt || data.canManage) ? (
        <Stack component={Paper} spacing={1} sx={{ p: 2, bgcolor: 'background.default' }}>
          <Typography fontWeight={700}>
            {data.accepted ? 'Offer accepted' : data.expiresAt ? 'Annual premium' : 'Proposed annual premium'}{' '}
            · {pounds(data.annualGbp)}
          </Typography>
          {data.expiresAt && (
            <Typography>Offer expiry · {expiryTime(new Date(data.expiresAt))} UK time</Typography>
          )}
          <Terms items={data.terms} />
          {!editing && data.canRenew && (
            <Button onClick={() => select({ action: WorkAction.Renew })}>Renew offer</Button>
          )}
          {!editing && data.canAccept && (
            <Button variant="contained" onClick={() => select({ action: WorkAction.Accept })}>
              Record acceptance
            </Button>
          )}
        </Stack>
      ) : (
        !data.canManage && <Alert severity="info">No offer is available yet.</Alert>
      )}
    </>
  )
}
