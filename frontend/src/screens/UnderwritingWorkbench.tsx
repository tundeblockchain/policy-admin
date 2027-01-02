import { useCallback, useState } from 'react'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { OfferSummary } from '../components/OfferSummary'
import type { ApplicationSummary } from '../api/applicationClient'
import type { QuoteInput } from '../api/quotes'
import { ConfigurationFailure } from '../api/configurationRequest'
import { WorkAction, type ActionInput, type EvidenceAttachment } from '../api/underwriting'
import type { UnderwritingClient } from '../api/underwritingClient'
import { useConfiguration } from '../state/useConfiguration'
import type { Selection } from '../state/underwritingLabels'
import { focusHeading } from '../utils/focusHeading'
import { UnderwritingCase } from '../components/UnderwritingCase'
import { UnderwritingHistory } from '../components/UnderwritingHistory'
import { UnderwritingForm } from '../components/UnderwritingForm'

type Props = {
  summary: ApplicationSummary
  client: UnderwritingClient
  illness: QuoteInput['criticalIllness']
  lock: (value: boolean) => void
}
export function UnderwritingWorkbench({ client, summary, illness, lock }: Props) {
  const load = useCallback((signal: AbortSignal) => client.process(summary, signal), [client, summary])
  const { mount, retry, data, setData, failure, setFailure, busy, run, reload } = useConfiguration(load)
  const [selection, setSelection] = useState<Selection>()
  const [saved, mark] = useState(false)
  function select(choice?: Selection) {
    if (choice && busy) return
    setSelection(choice)
    lock(!!choice)
    mark(false)
    setFailure(undefined)
  }
  function download(file: EvidenceAttachment) {
    if (!data || busy) return
    mark(false)
    void run(
      async (signal) => {
        try {
          await client.download(summary, signal, data, file)
        } catch (error) {
          if (!signal.aborted) setData(undefined)
          throw error
        }
      },
      () => undefined,
    )
  }
  function save(input: ActionInput) {
    if (!selection || !data) return
    const action = selection.action
    void run(
      async (signal) => {
        try {
          return await client.process(summary, signal, { action, input, current: data })
        } catch (error) {
          // Keep validation errors editable, but discard stale or restricted information.
          if (!signal.aborted && (!(error instanceof ConfigurationFailure) || error.status !== 400)) {
            select()
            setData(undefined)
          }
          throw error
        }
      },
      (next) => {
        select()
        setData(next)
        mark(true)
      },
    )
  }
  return (
    <Stack spacing={2} key={retry} ref={mount} sx={{ mt: 2, overflowWrap: 'anywhere' }}>
      <Typography variant="h3" tabIndex={-1} ref={focusHeading}>
        {data?.canManage ? 'Case overview' : 'Offer details'}
      </Typography>
      {!data && !failure && <Typography role="status">Checking application…</Typography>}
      {saved && (
        <Alert severity="success" role="status">
          Changes saved.
        </Alert>
      )}
      {failure && (
        <Alert
          severity="error"
          role="alert"
          ref={focusHeading}
          tabIndex={-1}
          action={!data && <Button onClick={reload}>Reload</Button>}
        >
          {failure}
        </Alert>
      )}
      {data &&
        (!data.submitted ? (
          <Alert severity="info">Submit the current disclosures before underwriting.</Alert>
        ) : (
          <>
            <OfferSummary data={data} editing={!!selection} select={select} />
            {selection ? (
              <UnderwritingForm
                data={data}
                selection={selection}
                illness={illness}
                busy={busy}
                cancel={() => select()}
                save={save}
              />
            ) : (
              data.canManage && (
                <>
                  <UnderwritingCase data={data} select={select} />
                  {data.attachments.map((file) => (
                    <Button disabled={busy} key={file.revision} onClick={() => download(file)}>
                      Download {file.fileName}
                      {data.attachments.some(
                        (other) => other.revision !== file.revision && other.fileName === file.fileName,
                      ) && ' · Request ' + file.relatedRevision + ' · Attachment ' + file.revision}
                    </Button>
                  ))}
                  {data.canOffer && (
                    <Button variant="contained" onClick={() => select({ action: WorkAction.Offer })}>
                      Create offer
                    </Button>
                  )}
                  <UnderwritingHistory items={data.history} />
                </>
              )
            )}
          </>
        ))}
    </Stack>
  )
}
