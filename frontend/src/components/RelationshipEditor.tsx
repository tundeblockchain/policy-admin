import { useId, useState } from 'react'
import { Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import type { PersonalRelationship } from '../api/personalRelationship'
import { RelationshipFields } from './RelationshipFields'
import { RelationshipSearch, type Person } from './RelationshipSearch'

export type EditTarget = { current?: PersonalRelationship; ending: boolean }
type Props = {
  target: EditTarget
  reference: string
  client: CustomerClient
  close: () => void
  reload: (saved: boolean) => void
}

export function RelationshipEditor({ target, reference, client, close, reload }: Props) {
  const { current, ending } = target
  const [person, setPerson] = useState<Person | undefined>(current)
  const [busy, setBusy] = useState(false)
  const title = useId()
  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      aria-labelledby={title}
      onClose={() => {
        if (!busy) close()
      }}
    >
      <DialogTitle id={title}>
        {ending ? 'End relationship' : current ? 'Amend relationship' : 'Add relationship'}
      </DialogTitle>
      <DialogContent sx={{ '&.MuiDialogContent-root': { pt: 2 } }}>
        {person ? (
          <RelationshipFields
            reference={reference}
            person={person}
            current={current}
            client={client}
            ending={ending}
            busy={busy}
            setBusy={setBusy}
            saved={() => reload(true)}
            reload={() => reload(false)}
          />
        ) : (
          <RelationshipSearch client={client} reference={reference} select={setPerson} />
        )}
      </DialogContent>
      <DialogActions>
        {!current && person && (
          <Button disabled={busy} onClick={() => setPerson(undefined)}>
            Change customer
          </Button>
        )}
        <Button disabled={busy} onClick={close}>
          Cancel
        </Button>
      </DialogActions>
    </Dialog>
  )
}
