import { labels, type Decision } from '../api/approvalActions'
import { useCallback, useRef, useState } from 'react'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { ApprovalFailure, type Queue, type ApprovalClient } from '../api/approvalClient'
import type { Proposal } from '../api/approvals'
import { ApprovalForm } from '../components/ApprovalForm'
import { ApprovalQueue } from '../components/ApprovalQueue'

type Props = { client: ApprovalClient; permissions: string[] }
function errorMessage(error: unknown) {
  if (error instanceof ApprovalFailure) {
    if (error.status === 409) return 'The request has changed or exceeds your authority. Refresh the queue.'
    if (error.status === 400) return 'Check the transaction, description and amount.'
    if (error.status === 404) return 'Request unavailable. Refresh the queue.'
  }
  return 'Unable to confirm this change. Refresh the queue before trying again.'
}

export function Approvals({ client, permissions }: Props) {
  const [queue, setQueue] = useState<Queue>()
  const rows = queue?.rows
  const [loadError, setLoadError] = useState('')
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [revision, setRevision] = useState(0)
  const [submitted, setSubmitted] = useState(0)
  const [busy, setBusy] = useState(false)
  const writing = useRef(false)
  const [denied, setDenied] = useState(false)
  function deny() {
    setQueue(undefined)
    setDenied(true)
  }
  const load = useCallback(() => {
    const request = new AbortController()
    void client.list(request.signal).then(
      (data) => {
        if (!request.signal.aborted) setQueue(data)
      },
      (reason) => {
        if (request.signal.aborted) return
        if (reason instanceof ApprovalFailure && reason.status === 403) return deny()
        setLoadError('Unable to load the approval queue.')
      },
    )
    return () => request.abort()
  }, [client])
  function refresh(message = '') {
    setQueue(undefined)
    setLoadError('')
    setError('')
    setSuccess(message)
    setRevision((n) => n + 1)
  }
  async function save(change: Proposal | Decision) {
    if (writing.current) return
    writing.current = true
    setBusy(true)
    setError('')
    setSuccess('')
    try {
      if ('action' in change) {
        await client.decide(change)
        refresh(labels[change.action].success)
      } else {
        await client.submit(change)
        setSubmitted((n) => n + 1)
        refresh('Request submitted.')
      }
    } catch (reason) {
      if (reason instanceof ApprovalFailure && reason.status === 403) return deny()
      setError(errorMessage(reason))
    } finally {
      writing.current = false
      setBusy(false)
    }
  }
  if (denied)
    return (
      <Alert severity="error" action={<Button onClick={client.recheck}>Recheck access</Button>}>
        Access denied.
      </Alert>
    )
  return (
    <Stack spacing={2} sx={{ mt: 2 }}>
      <Typography color="text.secondary">
        Demo requests use illustrative authority limits. No payments are made.
      </Typography>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Typography component="h2" variant="h6">
          Request history
        </Typography>
        <Button disabled={busy || (!rows && !loadError)} onClick={() => refresh()}>
          Refresh queue
        </Button>
      </Stack>
      {success && (
        <Alert role="status" severity="success">
          {success}
        </Alert>
      )}
      {error && <Alert severity="error">{error}</Alert>}
      {loadError && <Alert severity="error">{loadError}</Alert>}
      <Stack direction={{ xs: 'column', lg: 'row' }} alignItems={{ lg: 'flex-start' }} spacing={3}>
        {permissions.includes('approvals.submit') && (
          <Stack sx={{ flex: 2, minWidth: 0 }}>
            <ApprovalForm
              maximum={queue?.maximum}
              key={submitted}
              busy={busy || !rows}
              submit={(proposal) => void save(proposal)}
            />
          </Stack>
        )}
        <Stack key={revision} ref={load} sx={{ flex: 3, minWidth: 0 }}>
          {queue ? (
            <ApprovalQueue
              rows={queue.rows}
              busy={busy}
              permissions={permissions}
              maximum={queue.maximum}
              decide={(decision) => void save(decision)}
              error={error}
              clearError={() => setError('')}
            />
          ) : (
            !loadError && <Typography role="status">Loading requests…</Typography>
          )}
        </Stack>
      </Stack>
    </Stack>
  )
}
