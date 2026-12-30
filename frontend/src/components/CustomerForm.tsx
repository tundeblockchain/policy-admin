import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import { useRef, useState, type FormEvent } from 'react'
import { CustomerError, type CustomerClient } from '../api/customerClient'
import { readDetails, readMove } from '../utils/customerForm'
import { AddressFields, PersonalFields } from './CustomerFields'
import { focusHeading } from '../utils/focusHeading'

type Props = {
  client: CustomerClient
  reference?: string
  cancel: () => void
  saved: (reference: string) => void
}

function message(error: unknown) {
  if (error instanceof CustomerError) {
    if (error.status === 403) return 'Access denied. Contact your administrator.'
    if (error.status === 409)
      return 'Choose a move date after the first address and different from existing start dates.'
    if (error.status === 400) return 'Check the details and effective date, then try again.'
  }
  return 'Unable to confirm the save. Check the customer record before submitting again.'
}
export function CustomerForm({ client, reference, cancel, saved }: Props) {
  const form = useRef<HTMLFormElement>(null)
  const busy = useRef(false)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy.current) return
    const data = new FormData(event.currentTarget)
    busy.current = true
    setPending(true)
    setError('')
    try {
      const move = readMove(data)
      if (reference) {
        await client.move(reference, move)
        if (form.current) saved(reference)
      } else {
        const result = await client.register({ ...move, details: readDetails(data) })
        if (form.current) saved(result)
      }
    } catch (reason) {
      setError(message(reason))
    } finally {
      busy.current = false
      setPending(false)
    }
  }
  return (
    <Paper sx={{ p: { xs: 2, md: 3 } }}>
      <form ref={form} autoComplete="off" onSubmit={(e) => void submit(e)} aria-busy={pending}>
        <Stack
          spacing={3}
          component="fieldset"
          disabled={pending}
          sx={{ p: 0, m: 0, border: 0, minWidth: 0 }}
        >
          <Typography variant="h2" tabIndex={-1} ref={focusHeading}>
            {reference ? 'Change address' : 'Register customer'}
          </Typography>
          {!reference && <PersonalFields />}
          <AddressFields />
          {error && <Alert severity="error">{error}</Alert>}
          <Stack direction="row" spacing={1}>
            <Button variant="contained" disabled={pending} type="submit">
              {pending ? 'Saving…' : reference ? 'Save address' : 'Save customer'}
            </Button>
            <Button onClick={cancel} disabled={pending}>
              Cancel
            </Button>
          </Stack>
        </Stack>
      </form>
    </Paper>
  )
}
