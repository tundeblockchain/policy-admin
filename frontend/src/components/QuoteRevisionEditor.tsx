import { useState } from 'react'
import { Button, Paper, Stack, Typography } from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import type { Revision } from '../api/quoteHistory'
import type { QuoteInput } from '../api/quotes'
import { quoteInput } from '../state/quoteForm'
import { restoreForm } from '../state/savedQuotes'
import { focusHeading } from '../utils/focusHeading'
import { QuoteFields } from './QuoteFields'

type Props = {
  row: Revision
  customers?: CustomerClient
  busy: boolean
  cancel: () => void
  submit: (input: QuoteInput) => void
}
export function QuoteRevisionEditor({ row, customers, busy, cancel, submit }: Props) {
  const [values, setValues] = useState(() => restoreForm(row.input))
  const input = quoteInput(values, row.input.kind)
  return (
    <Paper sx={{ p: { xs: 2, md: 3 } }}>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          if (event.currentTarget === event.target && input && !busy) submit(input)
        }}
      >
        <Stack component="fieldset" disabled={busy} spacing={2} sx={{ border: 0, p: 0, m: 0, minWidth: 0 }}>
          <Typography variant="h2" ref={focusHeading} tabIndex={-1}>
            Revise {row.quote.reference}
          </Typography>
          <Typography>Saving creates a new revision and preserves the previous terms.</Typography>
          <QuoteFields
            values={values}
            change={setValues}
            customers={row.input.kind === 'Full' ? customers : undefined}
          />
          <Stack direction="row" spacing={1}>
            <Button type="submit" variant="contained" disabled={!input || busy}>
              Save revision
            </Button>
            <Button onClick={cancel} disabled={busy}>
              Cancel
            </Button>
          </Stack>
        </Stack>
      </form>
    </Paper>
  )
}
