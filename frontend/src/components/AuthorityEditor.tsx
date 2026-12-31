import { useState } from 'react'
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import { AdminFailure, type AdminClient, type AuthorityLimit } from '../api/adminClient'
import { validAmount } from '../api/approvals'

const pounds = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
const labels = { underwriting: 'Underwriting', claims: 'Claims' }
const fields = ['underwriting', 'claims'] as const
function valid(value: string) {
  return /^0+(?:\.0{1,2})?$/.test(value) || validAmount(value)
}
type Props = { limit: AuthorityLimit; name: string; client: AdminClient }
export function AuthorityEditor({ limit, name, client }: Props) {
  const initial = { underwriting: String(limit.underwriting), claims: String(limit.claims) }
  const [values, setValues] = useState(initial)
  const [open, setOpen] = useState(false)
  const [busy, setBusy] = useState(false)
  const [failure, setFailure] = useState('')
  const changed = fields.some((field) => Number(values[field]) !== limit[field])
  const ready = changed && fields.every((field) => valid(values[field])) && !busy && !failure
  async function save() {
    if (!ready) return
    setBusy(true)
    try {
      await client.save({
        uid: limit.uid,
        revision: limit.revision,
        underwriting: Number(values.underwriting),
        claims: Number(values.claims),
      })
      setOpen(false)
    } catch (error) {
      const status = error instanceof AdminFailure ? error.status : undefined
      setFailure(
        status === 409
          ? 'These limits have changed. Reload to see the latest amounts.'
          : status === 403
            ? 'You no longer have permission to change limits.'
            : 'Unable to confirm the change. Reload to check the saved amounts.',
      )
    } finally {
      setBusy(false)
    }
  }
  return (
    <Stack spacing={1}>
      <Button
        variant="outlined"
        aria-label={'Authority limits for ' + name}
        onClick={() => {
          setValues(initial)
          setOpen(true)
        }}
      >
        Authority limits
      </Button>
      {fields.map((field) => (
        <Typography variant="body2" key={field}>
          {labels[field]} {pounds.format(limit[field])}
        </Typography>
      ))}
      <Dialog
        open={open}
        onClose={() => {
          if (!busy) setOpen(false)
        }}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>Authority limits for {name}</DialogTitle>
        <DialogContent>
          <Stack spacing={3}>
            <Typography>
              Changes apply to pending and new requests. Set a limit to £0 to prevent approval of positive
              amounts. Permissions stay the same.
            </Typography>
            {fields.map((field) => (
              <TextField
                key={field}
                label={labels[field] + ' limit (£)'}
                value={values[field]}
                disabled={busy}
                slotProps={{ htmlInput: { inputMode: 'decimal' } }}
                onChange={(event) => setValues({ ...values, [field]: event.target.value })}
                error={!valid(values[field])}
                helperText={
                  !valid(values[field])
                    ? 'Enter zero or a positive GBP amount with up to two decimal places.'
                    : undefined
                }
              />
            ))}
            {failure && (
              <Alert
                severity="error"
                action={<Button onClick={() => window.location.reload()}>Reload</Button>}
              >
                {failure}
              </Alert>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button disabled={busy} onClick={() => setOpen(false)}>
            Cancel
          </Button>
          <Button variant="contained" disabled={!ready} onClick={() => void save()}>
            Save limits
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
