import { useCallback, useState } from 'react'
import { Alert, Button, Stack, Paper, Typography } from '@mui/material'
import type { MergeClient } from '../api/mergeClient'
import type { Pair } from '../api/customerMerge'
import { CustomerError } from '../api/customerClient'
import { CustomerRead } from '../components/CustomerRead'
import { MergeReviewCard } from '../components/MergeReviewCard'
import { MergePair } from '../components/MergePair'
import { MergeProposal } from '../components/MergeProposal'
import { focusHeading } from '../utils/focusHeading'

type Props = { client: MergeClient; mode: 'propose' | 'review'; back: () => void }
export function CustomerMerges({ client, mode, back }: Props) {
  const [pair, setPair] = useState<Pair>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<number>()
  const [success, setSuccess] = useState('')
  const list = useCallback((signal: AbortSignal) => client.list(signal), [client])
  const compare = useCallback(
    (signal: AbortSignal) => {
      if (!pair) throw new Error('Missing references')
      return client.compare(pair, signal)
    },
    [client, pair],
  )
  const proposing = mode === 'propose'
  async function submit(task: () => Promise<void>, message: string) {
    if (busy || (error && error !== 400)) return
    setBusy(true)
    setError(undefined)
    try {
      await task()
      setSuccess(message)
    } catch (failure) {
      setError(failure instanceof CustomerError ? failure.status : 500)
    } finally {
      setBusy(false)
    }
  }
  const blocked = busy || (error !== undefined && error !== 400)
  return (
    <Stack spacing={2}>
      <Button sx={{ alignSelf: 'start' }} disabled={busy} onClick={back}>
        Back to search
      </Button>
      <Typography variant="h2" ref={focusHeading} tabIndex={-1}>
        {proposing ? 'Propose a customer merge' : 'Review customer merges'}
      </Typography>
      {success ? (
        <Alert severity="success" role="status">
          <Typography>{success}</Typography>
          {proposing && (
            <Typography>
              An authorised colleague can review this request under Customers → Review merges.
            </Typography>
          )}
        </Alert>
      ) : proposing && client.propose ? (
        <Stack component={Paper} sx={{ p: 3 }} spacing={2}>
          <MergePair
            pair={pair}
            setPair={(next) => {
              setPair(next)
              setError(undefined)
            }}
            busy={busy}
          />
          {pair && (
            <CustomerRead
              read={compare}
              subject="the comparison"
              conflict="These records cannot be merged. Check the references, ownership and verification status."
            >
              {(comparison) => (
                <MergeProposal
                  comparison={comparison}
                  busy={blocked}
                  submit={(proposal) =>
                    void submit(() => client.submit(proposal), 'Merge submitted for independent approval.')
                  }
                />
              )}
            </CustomerRead>
          )}
        </Stack>
      ) : !proposing && client.decide ? (
        <CustomerRead read={list} subject="merge requests">
          {(rows) =>
            rows.length ? (
              <Stack spacing={2}>
                {rows.map((review) => (
                  <MergeReviewCard
                    key={review.id}
                    review={review}
                    busy={blocked}
                    act={(decision) =>
                      void submit(
                        () => client.act(decision),
                        decision.action === 'approve' ? 'Merge approved.' : 'Merge rejected.',
                      )
                    }
                  />
                ))}
              </Stack>
            ) : (
              <Typography role="status">No merge requests to review.</Typography>
            )
          }
        </CustomerRead>
      ) : (
        <Alert severity="error">Access denied.</Alert>
      )}
      {error && (
        <Alert severity="error">
          {error === 409
            ? 'The records or request have changed. Return to search and reload before continuing.'
            : error === 400
              ? 'Check the values and try again.'
              : error === 403 || error === 404
                ? 'This action is no longer available.'
                : 'Unable to confirm the result. Check the review queue before trying again.'}
        </Alert>
      )}
    </Stack>
  )
}
