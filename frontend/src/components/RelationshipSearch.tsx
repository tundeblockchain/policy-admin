import { useCallback, useState } from 'react'
import { Button, Stack, TextField, Typography } from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import { CustomerRead } from './CustomerRead'

export type Person = { relatedReference: string; displayName: string }
type Props = { client: CustomerClient; reference: string; select: (person: Person) => void }

export function RelationshipSearch({ client, reference, select }: Props) {
  const [query, setQuery] = useState('')
  const [term, setTerm] = useState('')
  const read = useCallback(
    async (signal: AbortSignal) => {
      const results = await client.search(term, signal)
      return results.filter((row) => row.reference !== reference)
    },
    [client, reference, term],
  )
  return (
    <Stack spacing={2}>
      <Stack
        component="form"
        spacing={1}
        onSubmit={(e) => {
          e.preventDefault()
          setTerm(query.trim())
        }}
      >
        <TextField
          label="Find a customer"
          helperText="Search by name or customer reference."
          required
          value={query}
          onChange={(e) => {
            setTerm('')
            setQuery(e.target.value)
          }}
        />
        <Button type="submit" variant="outlined" disabled={!query.trim()}>
          Search
        </Button>
      </Stack>
      {term && (
        <CustomerRead key={term} read={read}>
          {(rows) => (
            <Stack spacing={1}>
              {!rows.length && <Typography role="status">No other customers found.</Typography>}
              {rows.map(({ reference: relatedReference, givenNames, surname }) => {
                const displayName = givenNames + ' ' + surname
                return (
                  <Button
                    key={relatedReference}
                    sx={{ justifyContent: 'start', textAlign: 'left' }}
                    onClick={() => select({ relatedReference, displayName })}
                  >
                    Select {displayName} · {relatedReference}
                  </Button>
                )
              })}
            </Stack>
          )}
        </CustomerRead>
      )}
    </Stack>
  )
}
