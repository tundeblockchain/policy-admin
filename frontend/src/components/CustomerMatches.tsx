import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import type { Summary } from '../api/customer'

type Props = {
  matches: Summary[]
  open: (reference: string) => void
  cancel: () => void
  create: () => void
  pending: boolean
}

export function CustomerMatches({ matches, open, cancel, create, pending }: Props) {
  return (
    <Dialog open onClose={pending ? undefined : cancel} fullWidth maxWidth="sm">
      <DialogTitle>Possible existing customers</DialogTitle>
      <DialogContent>
        <Stack spacing={2}>
          <Typography>
            Open an existing record or create a separate customer. Opening a record discards the details you
            entered.
          </Typography>
          {matches.map((row) => (
            <Button
              key={row.reference}
              variant="outlined"
              disabled={pending}
              onClick={() => open(row.reference)}
            >
              Open {row.givenNames} {row.surname} · {row.reference}
            </Button>
          ))}
        </Stack>
      </DialogContent>
      <DialogActions sx={{ flexWrap: 'wrap' }}>
        <Button onClick={cancel} disabled={pending}>
          Back to form
        </Button>
        <Button onClick={create} disabled={pending}>
          Create separate customer
        </Button>
      </DialogActions>
    </Dialog>
  )
}
