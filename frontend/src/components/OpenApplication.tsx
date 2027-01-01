import { useCallback, useId, useRef, useState } from 'react'
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'
import type { ApplicationClient, ApplicationSummary } from '../api/applicationClient'
import { ConfigurationFailure } from '../api/configurationRequest'
import type { Revision } from '../api/quoteHistory'
import { ApplicationDetails } from './ApplicationDetails'
import { ApplicationDisclosures } from '../screens/ApplicationDisclosures'

type Props = { row: Revision; client: ApplicationClient; busy: boolean }

export function OpenApplication({ client, row, busy }: Props) {
  const [open, setOpen] = useState(false)
  const [disclosures, showDisclosures] = useState(false)
  const [editing, lock] = useState(false)
  const [summary, setSummary] = useState<ApplicationSummary>()
  const [failure, setFailure] = useState<string>()
  const active = useRef<AbortController | null>(null)
  const mount = useCallback(() => () => active.current?.abort(), [])
  const heading = useId()

  function close() {
    if (editing) return
    active.current?.abort()
    active.current = null
    setOpen(false)
    showDisclosures(false)
  }

  async function openDraft() {
    // Opening may create the draft. Only explicit user actions can trigger this request.
    if (busy || active.current) return
    const controller = new AbortController()
    active.current = controller
    setOpen(true)
    setSummary(undefined)
    setFailure(undefined)
    try {
      const result = await client.open(row, controller.signal)
      if (!controller.signal.aborted) setSummary(result)
    } catch (error) {
      if (!controller.signal.aborted)
        setFailure(error instanceof ConfigurationFailure ? error.message : 'Unable to open the application.')
    } finally {
      if (active.current === controller) active.current = null
    }
  }

  return (
    <>
      <Button
        ref={mount}
        variant="contained"
        aria-haspopup="dialog"
        sx={{ alignSelf: 'start' }}
        disabled={busy}
        onClick={() => void openDraft()}
      >
        Open application
      </Button>
      <Dialog open={open} onClose={close} aria-labelledby={heading} fullWidth maxWidth="sm">
        <DialogTitle id={heading}>Application {row.applicationReference}</DialogTitle>
        <DialogContent>
          {failure ? (
            <Alert severity="error">{failure}</Alert>
          ) : summary ? (
            <>
              <ApplicationDetails summary={summary} />
              {disclosures ? (
                <ApplicationDisclosures client={client.disclosures} summary={summary} lock={lock} />
              ) : (
                <Button variant="contained" sx={{ mt: 2 }} onClick={() => showDisclosures(true)}>
                  Review disclosures
                </Button>
              )}
            </>
          ) : (
            <Typography role="status">Opening application…</Typography>
          )}
        </DialogContent>
        <DialogActions>
          {failure && <Button onClick={() => void openDraft()}>Try again</Button>}
          <Button disabled={editing} onClick={close}>
            Close
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}
