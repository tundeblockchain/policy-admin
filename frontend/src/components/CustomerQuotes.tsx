import { Link } from 'react-router'
import { QuoteStatus } from '../api/quoteCodes'
import { useCallback } from 'react'
import { Alert, Button, Stack, Typography } from '@mui/material'
import type { QuoteClient } from '../api/quoteClient'
import { useConfiguration } from '../state/useConfiguration'
import { customerReferences, pounds } from '../state/savedQuotes'

export function CustomerQuotes({ client, reference }: { client: QuoteClient; reference: string }) {
  const load = useCallback(
    (signal: AbortSignal) => client.fetchRevisions(signal, reference),
    [client, reference],
  )
  const { mount, retry, data, failure, reload } = useConfiguration(load)
  // A joint life appears in either position. Keep applications attached to their exact source revision.
  const rows = data?.filter((row) => customerReferences(row.input).includes(reference))
  return (
    <Stack ref={mount} key={retry} spacing={1}>
      <Typography variant="subtitle1" fontWeight={700}>
        Quotations
      </Typography>
      {failure ? (
        <Alert severity="error" action={<Button onClick={reload}>Retry</Button>}>
          {failure}
        </Alert>
      ) : !rows ? (
        <Typography role="status">Loading linked quotes…</Typography>
      ) : !rows.length ? (
        <Typography role="status">No linked quotes.</Typography>
      ) : (
        rows.map(({ quote, revision, status, applicationReference }) => (
          <Button
            component={Link}
            key={quote.reference}
            to={'/quotes?quote=' + quote.reference}
            sx={{ justifyContent: 'start' }}
          >
            {quote.reference} · Revision {revision} · {QuoteStatus[status]} · {pounds(quote.annualGbp)}{' '}
            annually
            {applicationReference ? ' · ' + applicationReference : ''}
          </Button>
        ))
      )}
    </Stack>
  )
}
