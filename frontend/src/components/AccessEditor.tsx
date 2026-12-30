import { useState, useRef } from 'react'
import {
  Dialog,
  useMediaQuery,
  DialogActions,
  DialogContent,
  DialogTitle,
  Button,
  Alert,
  TextField,
  Checkbox,
  FormControlLabel,
  FormGroup,
  Typography,
} from '@mui/material'
import { AdminFailure, type AdminClient, type Directory, type Role, type User } from '../api/adminClient'

type Props = { target: User | Role; data: Directory; client: AdminClient; close: () => void }
function message(error: unknown) {
  if (error instanceof AdminFailure) {
    if (error.status === 409)
      return 'Conflict. Keep an active administrator with full access, check for duplicate names or reload the latest version.'
    if (error.status === 400) return 'Check the name and selected grants are valid for this scope.'
    if (error.status === 403) return 'Access denied. Reload to check your permissions.'
    if (error.status === 404) return 'Record no longer available. Reload to refresh.'
  }
  return 'Could not confirm the change. Reload before trying again.'
}

export function AccessEditor({ target, data, client, close }: Props) {
  const compact = useMediaQuery('(max-width: 320px)')
  const user = 'uid' in target
  const create = target.revision === undefined
  const [name, setName] = useState(user ? target.displayName : target.name)
  const [selected, setSelected] = useState(user ? target.roles : target.permissions)
  const [active, setActive] = useState(user && target.active)
  const [error, setError] = useState('')
  const [invalid, setInvalid] = useState(false)
  const [pending, setPending] = useState(false)
  const busy = useRef(false)
  const field = useRef<HTMLInputElement>(null)
  const options = user ? data.roles.map((role) => role.name) : data.permissions
  async function save() {
    if (busy.current) return
    if (create && !name.trim()) {
      setInvalid(true)
      field.current?.focus()
      return
    }
    busy.current = true
    setPending(true)
    setError('')
    try {
      await client.save(
        user
          ? { uid: target.uid, roles: selected, active, revision: target.revision }
          : { name: name.trim(), permissions: selected, revision: target.revision },
      )
      close()
    } catch (reason) {
      setError(message(reason))
    } finally {
      busy.current = false
      setPending(false)
    }
  }
  return (
    <Dialog
      fullWidth
      fullScreen={compact}
      open
      onClose={pending ? undefined : close}
      aria-labelledby="editor-title"
    >
      <DialogTitle id="editor-title">{create ? 'Create role' : 'Edit ' + name}</DialogTitle>
      <DialogContent dividers sx={{ px: compact ? 1.5 : 3 }}>
        {create && (
          <TextField
            label="Role name"
            required
            fullWidth
            inputRef={field}
            error={invalid}
            helperText={invalid ? 'Enter a role name.' : undefined}
            value={name}
            disabled={pending}
            onChange={(e) => {
              setName(e.target.value)
              setInvalid(false)
            }}
          />
        )}
        {user && (
          <>
            <Typography>
              {target.username || 'Username required'} · {target.brokerageId ?? 'Internal'}
            </Typography>
            <FormControlLabel
              label="Active"
              control={
                <Checkbox checked={active} disabled={pending} onChange={(e) => setActive(e.target.checked)} />
              }
            />
          </>
        )}
        <Typography variant="h2" id="grant-label" sx={{ mt: 2 }}>
          {user ? 'Assigned roles' : 'Permissions'}
        </Typography>
        <FormGroup role="group" aria-labelledby="grant-label">
          {options.map((option) => (
            <FormControlLabel
              key={option}
              label={option}
              sx={{ minHeight: 44 }}
              control={
                <Checkbox
                  disabled={pending}
                  checked={selected.includes(option)}
                  onChange={(e) =>
                    setSelected(
                      e.target.checked ? [...selected, option] : selected.filter((value) => value !== option),
                    )
                  }
                />
              }
            />
          ))}
        </FormGroup>
        {error && <Alert severity="error">{error}</Alert>}
      </DialogContent>
      <DialogActions disableSpacing sx={{ gap: 1, flexWrap: 'wrap' }}>
        <Button disabled={pending} onClick={close}>
          Cancel
        </Button>
        <Button variant="contained" disabled={pending} onClick={() => void save()}>
          {pending ? 'Saving…' : 'Save changes'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
