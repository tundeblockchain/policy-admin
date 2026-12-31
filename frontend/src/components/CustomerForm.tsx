import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import { useRef, useState, type FormEvent } from 'react'
import { CustomerError, type CustomerClient } from '../api/customerClient'
import { readDetails, readMove } from '../utils/customerForm'
import { AddressFields, PersonalFields } from './CustomerFields'
import type { Registration, Summary } from '../api/customer'
import { CustomerMatches } from './CustomerMatches'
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
  const [review, setReview] = useState<{ registration: Registration; matches: Summary[] }>()
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy.current || review) return
    let checking = !reference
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
        const registration = { ...move, details: readDetails(data) }
        const { givenNames, surname, dateOfBirth } = registration.details.personal
        const matches = await client.matches({
          givenNames,
          surname,
          dateOfBirth,
          postcode: move.address.postcode,
          effectiveFrom: move.effectiveFrom,
        })
        if (!form.current) return
        checking = false
        if (matches.length) {
          setReview({ registration, matches })
          return
        }
        const result = await client.register(registration)
        if (form.current) saved(result)
      }
    } catch (reason) {
      setError(
        checking && !(reason instanceof CustomerError && reason.status === 403)
          ? 'Unable to check for existing customers. No record has been created. Try again.'
          : message(reason),
      )
    } finally {
      busy.current = false
      setPending(false)
    }
  }
  async function createSeparate() {
    if (!review || busy.current) return
    busy.current = true
    setPending(true)
    setError('')
    try {
      const reference = await client.register(review.registration)
      if (form.current) saved(reference)
    } catch (reason) {
      setError(message(reason))
    } finally {
      busy.current = false
      setReview(undefined)
      setPending(false)
    }
  }
  return (
    <Paper sx={{ p: { xs: 2, md: 3 } }}>
      {review && (
        <CustomerMatches
          matches={review.matches}
          open={saved}
          cancel={() => setReview(undefined)}
          pending={pending}
          create={() => void createSeparate()}
        />
      )}
      <form ref={form} autoComplete="off" onSubmit={(e) => void submit(e)} aria-busy={pending}>
        <Stack
          spacing={3}
          component="fieldset"
          disabled={pending || !!review}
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
