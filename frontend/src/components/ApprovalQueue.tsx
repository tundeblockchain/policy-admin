import { useState } from 'react'
import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { transactions, type Approval } from '../api/approvals'
import { availableActions, labels, type Action, type Decision } from '../api/approvalActions'
import { DecisionDialog } from './DecisionDialog'

const currency = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
const when = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
const colors = {
  Pending: 'default',
  Approved: 'success',
  Referred: 'warning',
  Rejected: 'error',
  Withdrawn: 'default',
} as const
function Details({ row }: { row: Approval }) {
  return (
    <Stack spacing={0.75} sx={{ minWidth: 0 }}>
      <Typography fontWeight={700}>
        {transactions[row.transaction]}
        {row.amount !== null && ' · ' + currency.format(row.amount)}
      </Typography>
      <Typography sx={{ whiteSpace: 'pre-wrap' }}>{row.description}</Typography>
      {row.reason && <Typography variant="body2">Reason: {row.reason}</Typography>}
      <Typography color="text.secondary" variant="body2">
        Submitted by {row.maker}
        {row.checker && ' · ' + row.status + ' by ' + row.checker}
      </Typography>
      <Typography color="text.secondary" variant="caption">
        Updated by {row.changedBy} ·{' '}
        <time dateTime={row.dateModified}>{when.format(new Date(row.dateModified))}</time>
      </Typography>
      <Typography color="text.secondary" variant="caption">
        Reference {row.id}
      </Typography>
    </Stack>
  )
}

type Props = {
  rows: Approval[]
  permissions: string[]
  busy: boolean
  maximum: number
  error: string
  clearError: () => void
  decide: (decision: Decision) => void
}
export function ApprovalQueue({ rows, permissions, busy, maximum, error, clearError, decide }: Props) {
  const [review, setReview] = useState<{ row: Approval; action: Action }>()
  if (!rows.length) return <Typography>No requests yet.</Typography>
  return (
    <Stack spacing={2}>
      {rows.map((row) => (
        <Paper key={row.id} component="article" sx={{ p: 2.5 }}>
          <Stack spacing={2} direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between">
            <Details row={row} />
            <Stack spacing={1} alignItems="start" sx={{ flexShrink: 0 }}>
              <Chip label={row.status} color={colors[row.status]} />
              {availableActions(row, permissions).map((action) => (
                <Button
                  key={action}
                  variant={action === 'approve' || action === 'resubmit' ? 'contained' : 'outlined'}
                  color={action === 'reject' || action === 'withdraw' ? 'error' : 'primary'}
                  disabled={busy}
                  aria-label={labels[action].button + ' ' + row.description}
                  onClick={() => {
                    clearError()
                    setReview({ row, action })
                  }}
                >
                  {labels[action].button}
                </Button>
              ))}
            </Stack>
          </Stack>
        </Paper>
      ))}
      {review && (
        <DecisionDialog
          {...review}
          busy={busy}
          decide={decide}
          cancel={() => setReview(undefined)}
          error={error}
          maximum={maximum}
        >
          <Details row={review.row} />
        </DecisionDialog>
      )}
    </Stack>
  )
}
