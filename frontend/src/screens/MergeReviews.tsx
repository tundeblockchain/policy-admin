import { useCallback, useRef, useState } from 'react'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { CustomerError } from '../api/customerClient'
import type { MergeDecision } from '../api/customerMerge'
import type { MergeClient } from '../api/mergeClient'
import { CustomerRead } from '../components/CustomerRead'
import { MergeReviewCard } from '../components/MergeReviewCard'

function message(status: number) {
  if (status === 409) return 'The records or request have changed. Refresh the queue before continuing.'
  if (status === 400) return 'Check the rejection reason and try again.'
  if (status === 403 || status === 404) return 'This action is no longer available.'
  return 'Unable to confirm the result. Refresh the queue before trying again.'
}

export function MergeReviews({ client }: { client: MergeClient }) {
  const [busy, setBusy] = useState(false)
  const writing = useRef(false)
  const [error, setError] = useState<number>()
  const [success, setSuccess] = useState('')
  const [revision, setRevision] = useState(0)
  const list = useCallback((signal: AbortSignal) => client.list(signal), [client])
  function refresh(result = '') {
    setRevision((value) => value + 1)
    setError(undefined)
    setSuccess(result)
  }
  const blocked = busy || (error !== undefined && error !== 400)
  async function decide(decision: MergeDecision) {
    if (writing.current || blocked) return
    writing.current = true
    setBusy(true)
    setError(undefined)
    setSuccess('')
    try {
      await client.act(decision)
      refresh(decision.action === 'approve' ? 'Merge approved.' : 'Merge rejected.')
    } catch (failure) {
      setError(failure instanceof CustomerError ? failure.status : 500)
    } finally {
      writing.current = false
      setBusy(false)
    }
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Typography variant="h6" component="h2">
          Review customer merges
        </Typography>
        <Button disabled={busy} onClick={() => refresh()}>
          Refresh queue
        </Button>
      </Stack>
      {success && (
        <Alert severity="success" role="status">
          {success}
        </Alert>
      )}
      {error && <Alert severity="error">{message(error)}</Alert>}
      <CustomerRead key={revision} read={list} subject="merge requests">
        {(rows) =>
          rows.length ? (
            <Stack spacing={2}>
              {rows.map((review) => (
                <MergeReviewCard
                  key={review.id}
                  review={review}
                  busy={blocked}
                  act={(decision) => void decide(decision)}
                />
              ))}
            </Stack>
          ) : (
            <Typography role="status">No merge requests to review.</Typography>
          )
        }
      </CustomerRead>
    </Stack>
  )
}
