import { useState } from 'react'
import {
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Paper,
  Stack,
  Typography,
} from '@mui/material'
import { transactions, type Approval } from '../api/approvals'

const currency = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
function Details({ row }: { row: Approval }) {
  return (
    <Stack spacing={0.75} sx={{ minWidth: 0 }}>
      <Typography fontWeight={700}>
        {transactions[row.transaction]}
        {row.amount !== null && ' · ' + currency.format(row.amount)}
      </Typography>
      <Typography sx={{ whiteSpace: 'pre-wrap' }}>{row.description}</Typography>
      <Typography color="text.secondary" variant="body2">
        Submitted by {row.maker}
        {row.checker && ' · Approved by ' + row.checker}
      </Typography>
      <Typography color="text.secondary" variant="caption">
        Reference {row.id}
      </Typography>
    </Stack>
  )
}

type Props = { rows: Approval[]; busy: boolean; approve?: (id: string) => void }
export function ApprovalQueue({ rows, busy, approve }: Props) {
  const [review, setReview] = useState<Approval>()
  if (!rows.length) return <Typography>No requests yet.</Typography>
  return (
    <Stack spacing={2}>
      {rows.map((row) => (
        <Paper key={row.id} component="article" sx={{ p: 2.5 }}>
          <Stack spacing={2} direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between">
            <Details row={row} />
            <Stack spacing={1} alignItems="start">
              <Chip label={row.status} color={row.status === 'Approved' ? 'success' : 'default'} />
              {approve && row.canApprove && row.status === 'Pending' && (
                <Button
                  variant="contained"
                  disabled={busy}
                  aria-label={'Approve ' + row.description}
                  onClick={() => setReview(row)}
                >
                  Approve
                </Button>
              )}
            </Stack>
          </Stack>
        </Paper>
      ))}
      {review && approve && (
        <Dialog open aria-labelledby="approval-title" onClose={() => setReview(undefined)}>
          <DialogTitle id="approval-title">Approve this request?</DialogTitle>
          <DialogContent>
            <Details row={review} />
          </DialogContent>
          <DialogActions sx={{ flexWrap: 'wrap' }}>
            <Button onClick={() => setReview(undefined)}>Cancel</Button>
            <Button
              variant="contained"
              disabled={busy}
              onClick={() => {
                setReview(undefined)
                approve(review.id)
              }}
            >
              Confirm approval
            </Button>
          </DialogActions>
        </Dialog>
      )}
    </Stack>
  )
}
