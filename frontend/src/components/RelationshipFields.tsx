import { useRef, useState, type FormEvent } from 'react'
import { Alert, Button, Stack, TextField, Typography } from '@mui/material'
import {
  typeLabels,
  validType,
  type PersonalRelationship,
  type RelationshipInput,
} from '../api/personalRelationship'
import { CustomerError, type CustomerClient } from '../api/customerClient'
import type { Person } from './RelationshipSearch'

type Props = {
  person: Person
  reference: string
  client: CustomerClient
  current?: PersonalRelationship
  ending: boolean
  busy: boolean
  setBusy: (value: boolean) => void
  saved: () => void
  reload: () => void
}

function failure(status: number) {
  if (status === 400) return 'Check the relationship type and dates and try again.'
  if (status === 409)
    return 'The records changed or these dates overlap another relationship. Reload before continuing.'
  if (status === 403 || status === 404)
    return 'This relationship is no longer available. Reload to check access.'
  return 'The save could not be confirmed. Reload to check before trying again.'
}

export function RelationshipFields({
  person,
  reference,
  client,
  current,
  ending,
  busy,
  setBusy,
  saved,
  reload,
}: Props) {
  const [type, setType] = useState(current?.type ?? '')
  const [start, setStart] = useState(current?.effectiveFrom ?? '')
  const [end, setEnd] = useState(current?.effectiveUntilExclusive ?? '')
  const [error, setError] = useState<number>()
  const endField = useRef<HTMLInputElement>(null)
  const submitting = useRef(false)
  const blocked = !!error && error !== 400
  const invalid = !!end && !!start && end <= start
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current || blocked || !validType(type)) return
    if (invalid) {
      endField.current?.focus()
      return
    }
    const input: RelationshipInput = {
      relatedReference: person.relatedReference,
      type,
      effectiveFrom: start,
      effectiveUntilExclusive: end || null,
    }
    submitting.current = true
    setBusy(true)
    setError(undefined)
    try {
      await client.savePersonalRelationship(reference, input, current)
      saved()
    } catch (reason) {
      setError(reason instanceof CustomerError ? reason.status : 500)
    } finally {
      submitting.current = false
      setBusy(false)
    }
  }
  return (
    <Stack component="form" spacing={2} onSubmit={(event) => void submit(event)}>
      <Typography>
        {person.displayName} · {person.relatedReference}
      </Typography>
      <TextField
        label="Relationship type"
        select
        required
        value={type}
        onChange={(e) => setType(e.target.value)}
        disabled={ending || busy || blocked}
        helperText={
          type === 'DependsOn'
            ? 'The current customer depends on this person.'
            : 'Choose how this person relates to the current customer.'
        }
        slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
      >
        <option value="">Select relationship</option>
        {Object.entries(typeLabels).map(([value, label]) => (
          <option key={value} value={value}>
            {label}
          </option>
        ))}
      </TextField>
      <TextField
        label="Effective from"
        type="date"
        required
        value={start}
        onChange={(e) => setStart(e.target.value)}
        disabled={ending || busy || blocked}
        slotProps={{ inputLabel: { shrink: true } }}
      />
      <TextField
        label="End date (exclusive)"
        type="date"
        required={ending}
        inputRef={endField}
        value={end}
        onChange={(e) => setEnd(e.target.value)}
        disabled={busy || blocked}
        error={invalid}
        slotProps={{ inputLabel: { shrink: true } }}
        helperText={
          invalid
            ? 'Enter an end date after the start date.'
            : 'The relationship stops applying on this date.'
        }
      />
      {error && (
        <Alert severity="error" action={blocked ? <Button onClick={reload}>Reload</Button> : undefined}>
          {failure(error)}
        </Alert>
      )}
      <Button type="submit" variant="contained" disabled={busy || blocked}>
        {busy ? 'Saving…' : 'Save relationship'}
      </Button>
    </Stack>
  )
}
