import { useCallback, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { Button, Paper, Stack, TextField, Typography } from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import type { QuoteClient } from '../api/quoteClient'
import { CustomerForm } from '../components/CustomerForm'
import { Customer360 } from './Customer360'
import { mergeReviewPath } from '../state/approvalQueues'
import type { MergeClient } from '../api/mergeClient'
import { CustomerMerges } from './CustomerMerges'
import { CustomerRead } from '../components/CustomerRead'

type Props = { quotes?: QuoteClient; merges?: MergeClient; client: CustomerClient; editable: boolean }
function RecordView({ client, editable, reference, quotes }: Props & { reference: string }) {
  const [changing, setChanging] = useState<string>()
  const get = useCallback((signal: AbortSignal) => client.get(reference, signal), [client, reference])
  const close = () => setChanging(undefined)
  return (
    <>
      <Button component={Link} to="/customers" sx={{ alignSelf: 'start' }}>
        Back to search
      </Button>
      {changing && editable ? (
        <CustomerForm client={client} reference={changing} cancel={close} saved={close} />
      ) : (
        <CustomerRead read={get}>
          {(customer) => (
            <Customer360
              quotes={quotes}
              client={client}
              customer={customer}
              change={editable ? () => setChanging(customer.reference) : undefined}
            />
          )}
        </CustomerRead>
      )}
    </>
  )
}

export function Customers({ client, editable, merges, quotes }: Props) {
  const { reference } = useParams()
  const navigate = useNavigate()
  const [proposing, setProposing] = useState(false)
  const [register, setRegister] = useState(false)
  const [query, setQuery] = useState('')
  const [search, setSearch] = useState({ term: '', id: 0 })
  const read = useCallback((signal: AbortSignal) => client.search(search.term, signal), [client, search])
  function created(id: string) {
    setRegister(false)
    void navigate('/customers/' + id)
  }
  return (
    <Stack spacing={2} sx={{ mt: 3 }}>
      {reference ? (
        <RecordView
          key={reference}
          reference={reference}
          client={client}
          editable={editable}
          quotes={quotes}
        />
      ) : proposing && merges?.propose ? (
        <CustomerMerges client={merges} back={() => setProposing(false)} />
      ) : register && editable ? (
        <CustomerForm client={client} cancel={() => setRegister(false)} saved={created} />
      ) : (
        <>
          <Stack
            component="form"
            direction={{ xs: 'column', md: 'row' }}
            spacing={2}
            alignItems={{ md: 'center' }}
            onSubmit={(event) => {
              event.preventDefault()
              setSearch({ term: query, id: search.id + 1 })
            }}
          >
            <TextField
              label="Search by name or reference"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              sx={{ flex: 1 }}
              autoComplete="off"
            />
            <Button type="submit" variant="outlined">
              Search
            </Button>
            {editable && (
              <Button variant="contained" type="button" onClick={() => setRegister(true)}>
                Register customer
              </Button>
            )}
          </Stack>
          {merges && (
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={1}>
              {merges.propose && (
                <Button variant="outlined" onClick={() => setProposing(true)}>
                  Propose merge
                </Button>
              )}
              {merges.decide && (
                <Button variant="outlined" component={Link} to={mergeReviewPath}>
                  Review merges
                </Button>
              )}
            </Stack>
          )}
          <CustomerRead key={search.id} read={read}>
            {(rows) => (
              <Stack component={Paper} spacing={1} sx={{ p: 2 }}>
                <Typography variant="h2">Search results</Typography>
                {!rows.length && <p role="status">No matching customers.</p>}
                {rows.map((row) => (
                  <Button
                    component={Link}
                    key={row.reference}
                    to={'/customers/' + row.reference}
                    sx={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 1 }}
                  >
                    <span>
                      {row.givenNames} {row.surname}
                    </span>
                    <span>{row.reference}</span>
                  </Button>
                ))}
              </Stack>
            )}
          </CustomerRead>
        </>
      )}
    </Stack>
  )
}
