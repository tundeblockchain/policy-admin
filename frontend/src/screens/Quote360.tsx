import { useState } from 'react'
import { Link } from 'react-router'
import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import type { Revision } from '../api/quoteHistory'
import { QuoteStatus, type SimpleCommand } from '../api/quoteCodes'
import type { QuoteInput } from '../api/quotes'
import type { CustomerClient } from '../api/customerClient'
import type { ApplicationClient } from '../api/applicationClient'
import { OpenApplication } from '../components/OpenApplication'
import { expiryTime, revisionHistory } from '../state/savedQuotes'
import { QuoteActions } from '../components/QuoteActions'
import { QuoteResult } from '../components/QuoteResult'
import { QuoteRevisionEditor } from '../components/QuoteRevisionEditor'
import { formatDate } from '../utils/productForm'

type Props = {
  row: Revision
  rows: Revision[]
  customers?: CustomerClient
  applications?: ApplicationClient
  breakdown: boolean
  busy: boolean
  submit: (command: SimpleCommand | QuoteInput) => void
}
export function Quote360({ row, rows, customers, applications, breakdown, busy, submit }: Props) {
  const [edit, setEdit] = useState(false)
  const { input, quote, applicationReference, parentReference, revision, status } = row
  const source = rows.find((item) => item.quote.reference === parentReference)
  if (edit)
    return (
      <QuoteRevisionEditor
        row={row}
        customers={customers}
        busy={busy}
        cancel={() => setEdit(false)}
        submit={submit}
      />
    )
  return (
    <>
      <Stack component={Paper} spacing={1} sx={{ p: 2 }}>
        <Stack direction="row" alignItems="center" useFlexGap flexWrap="wrap" spacing={1}>
          <Typography variant="h2">Quote 360°</Typography>
          <Chip
            label={QuoteStatus[status]}
            color={status === QuoteStatus.Expired ? 'warning' : 'primary'}
            size="small"
          />
          <Typography>Revision {revision}</Typography>
        </Stack>
        <Typography>Expiry · {expiryTime(new Date(row.expiresAt))} UK time</Typography>
        {applicationReference && (
          <Typography fontWeight={700}>Application · {applicationReference}</Typography>
        )}
        {applications &&
          customers &&
          applicationReference &&
          status === QuoteStatus.Converted &&
          input.kind === 'Full' && <OpenApplication client={applications} row={row} busy={busy} />}
        <QuoteActions busy={busy} row={row} submit={submit} edit={() => setEdit(true)} />
      </Stack>
      <QuoteResult input={input} quote={quote} breakdown={breakdown} />
      <Stack component={Paper} spacing={1} sx={{ p: 2 }}>
        <Typography variant="h2">Lives assured</Typography>
        {[input.firstLife, input.secondLife].map(
          (life, index) =>
            life && (
              <Stack
                key={index === 0 ? 'first' : 'second'}
                direction="row"
                useFlexGap
                flexWrap="wrap"
                alignItems="center"
                spacing={1}
              >
                <Typography>
                  {index === 0 ? 'First' : 'Second'} life · {life.smoker ? 'Smoker' : 'Non-smoker'}
                </Typography>
                {'customerReference' in life && life.customerReference ? (
                  <Button component={Link} to={'/customers/' + encodeURIComponent(life.customerReference)}>
                    {life.customerReference}
                  </Button>
                ) : (
                  'dateOfBirth' in life && <Typography>Born {formatDate(life.dateOfBirth)}</Typography>
                )}
              </Stack>
            ),
        )}
      </Stack>
      <Stack component={Paper} spacing={1} sx={{ p: 2 }}>
        <Typography variant="h2">Revision history</Typography>
        {revision === 1 && source && (
          <Button component={Link} to={'/quotes?quote=' + source.quote.reference}>
            Duplicated from {source.quote.reference}
          </Button>
        )}
        {revisionHistory(row, rows).map((item) => (
          <Button
            component={Link}
            disabled={busy}
            sx={{ justifyContent: 'start' }}
            key={item.quote.reference}
            aria-current={item === row ? 'page' : undefined}
            to={'/quotes?quote=' + item.quote.reference}
          >
            Revision {item.revision} · {item.quote.reference} · {QuoteStatus[item.status]}
          </Button>
        ))}
      </Stack>
    </>
  )
}
