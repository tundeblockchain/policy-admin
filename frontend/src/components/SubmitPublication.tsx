import { useCallback, useRef, useState } from 'react'
import { Alert, Button, Stack } from '@mui/material'
import { Link } from 'react-router'
import type { PublicationClient } from '../api/publicationClient'
import { ConfigurationFailure } from '../api/configurationRequest'
import type { Target } from '../api/publications'

type Props = Target & {
  status: string
  client: PublicationClient
  onSubmitted: () => void
}

export function SubmitPublication({ status, client, kind, versionId, onSubmitted }: Props) {
  const [busy, setBusy] = useState(false)
  const [failure, setFailure] = useState('')
  const active = useRef<AbortController | null>(null)
  const mount = useCallback(() => () => active.current?.abort(), [])
  const eligible = ['Draft', 'Rejected', 'Withdrawn'].includes(status)
  async function submit() {
    if (active.current || !eligible) return
    const controller = new AbortController()
    active.current = controller
    setBusy(true)
    setFailure('')
    try {
      await client.submit({ kind, versionId }, controller.signal)
      if (!controller.signal.aborted) onSubmitted()
    } catch (error) {
      if (!controller.signal.aborted)
        setFailure(
          error instanceof ConfigurationFailure
            ? error.message
            : 'Unable to confirm submission. Check the publications queue before retrying.',
        )
    } finally {
      if (!controller.signal.aborted) {
        active.current = null
        setBusy(false)
      }
    }
  }
  return (
    <Stack ref={mount} spacing={1} alignItems="start">
      {failure && <Alert severity="error">{failure}</Alert>}
      {eligible && (
        <Button variant="outlined" disabled={busy} onClick={() => void submit()}>
          {busy ? 'Submitting…' : 'Submit for approval'}
        </Button>
      )}
      {(!eligible || failure) && (
        <Button component={Link} to="/approvals?queue=publications">
          View publications
        </Button>
      )}
    </Stack>
  )
}
