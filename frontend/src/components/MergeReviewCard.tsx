import { useRef, useState } from 'react'
import { Alert, Button, Paper, Stack, TextField, Typography } from '@mui/material'
import type { MergeReview, MergeDecision } from '../api/customerMerge'
import { MergeFields } from './MergeFields'

type Props = { review: MergeReview; busy: boolean; act: (decision: MergeDecision) => void }
export function MergeReviewCard({ review, busy, act }: Props) {
  const { comparison, id, revision, canDecide, makerName, choices } = review
  const [reason, setReason] = useState('')
  const [invalid, setInvalid] = useState(false)
  const input = useRef<HTMLInputElement>(null)
  function reject() {
    if (!reason.trim()) {
      setInvalid(true)
      input.current?.focus()
      return
    }
    act({ id, revision, action: 'reject', reason: reason.trim() })
  }
  return (
    <Stack component={Paper} spacing={2} sx={{ p: 3 }}>
      <Typography variant="h2" component="h3">
        Merge #{id} · Proposed by {makerName}
      </Typography>
      {comparison ? (
        <>
          <MergeFields comparison={comparison} choices={choices} />
          {canDecide ? (
            <Stack spacing={2}>
              <TextField
                label="Rejection reason"
                value={reason}
                inputRef={input}
                disabled={busy}
                error={invalid}
                helperText={invalid ? 'Enter a reason to reject this merge.' : 'Required for rejection only.'}
                onChange={(e) => {
                  setReason(e.target.value)
                  setInvalid(false)
                }}
              />
              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <Button
                  disabled={busy || !!reason.trim()}
                  variant="contained"
                  onClick={() => act({ id, revision, action: 'approve' })}
                >
                  Approve merge
                </Button>
                <Button disabled={busy} variant="outlined" color="error" onClick={reject}>
                  Reject merge
                </Button>
              </Stack>
            </Stack>
          ) : (
            <Typography>Awaiting an independent reviewer.</Typography>
          )}
        </>
      ) : (
        <Alert severity="warning">This comparison is out of date. A new proposal is required.</Alert>
      )}
    </Stack>
  )
}
