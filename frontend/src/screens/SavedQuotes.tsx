import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { Alert, Button, Stack, Typography } from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import type { QuoteClient } from '../api/quoteClient'
import type { ApplicationClient } from '../api/applicationClient'
import type { Revision } from '../api/quoteHistory'
import type { SimpleCommand } from '../api/quoteCodes'
import type { QuoteInput } from '../api/quotes'
import { QuoteRegister, type Filters } from '../components/QuoteRegister'
import { QuoteComparison } from '../components/QuoteComparison'
import { useConfiguration } from '../state/useConfiguration'
import { focusHeading } from '../utils/focusHeading'
import { Quote360 } from './Quote360'

export type QuoteWorkspaceProps = {
  client: QuoteClient
  customers?: CustomerClient
  applications?: ApplicationClient
  breakdown: boolean
}
type Props = QuoteWorkspaceProps & { reference: string | null }
export function SavedQuotes({ client, customers, applications, breakdown, reference }: Props) {
  const [filters, update] = useState<Filters>({ search: '', selected: [] })
  const [comparison, setComparison] = useState<Revision[]>()
  const navigate = useNavigate()
  const { mount, retry, data, failure, reload, run, busy, setFailure } = useConfiguration(
    client.fetchRevisions,
  )
  const rows = data?.filter((row) => row.input.kind === 'Quick' || customers)
  const selected = rows?.find((row) => row.quote.reference === reference)
  function submit(command: SimpleCommand | QuoteInput) {
    if (!selected) return
    void run(
      (signal) => client.update(selected.quote.reference, command, signal),
      (result) => {
        // A successor can supersede its parent. Refresh all displayed statuses after any write.
        reload()
        void navigate('/quotes?quote=' + result.quote.reference)
      },
    )
  }
  function compare() {
    void run((signal) => client.fetchRevisions(signal, filters.selected), setComparison)
  }
  return (
    <Stack spacing={2} ref={mount} key={retry} sx={{ mt: 3 }}>
      <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
        {reference !== null ? (
          <Button component={Link} disabled={busy} to="/quotes" onClick={() => setFailure(undefined)}>
            Back to saved quotes
          </Button>
        ) : (
          comparison && <Button onClick={() => setComparison(undefined)}>Back to saved quotes</Button>
        )}
        <Button variant="contained" disabled={busy} component={Link} to="/quotes?view=new">
          New quote
        </Button>
        {applications?.underwriting?.queue && customers && (
          <Button variant="outlined" component={Link} to="/underwriting" disabled={busy}>
            Underwriting queue
          </Button>
        )}
      </Stack>
      {failure && (
        <Alert
          severity="error"
          tabIndex={-1}
          ref={focusHeading}
          action={<Button onClick={reload}>Reload</Button>}
        >
          {failure}
        </Alert>
      )}
      {busy && <Typography role="status">Checking saved quotes…</Typography>}
      {!rows ? (
        !failure && <Typography role="status">Loading saved quotes…</Typography>
      ) : reference !== null ? (
        selected ? (
          <Quote360
            key={reference}
            row={selected}
            rows={rows}
            customers={customers}
            applications={applications}
            breakdown={breakdown}
            busy={busy}
            submit={submit}
          />
        ) : (
          <Alert severity="warning">This quote is unavailable.</Alert>
        )
      ) : comparison ? (
        <QuoteComparison rows={comparison} />
      ) : (
        <QuoteRegister rows={rows} filters={filters} update={update} busy={busy} compare={compare} />
      )}
    </Stack>
  )
}
