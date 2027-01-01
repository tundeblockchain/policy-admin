import { useId, useState } from 'react'
import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import type { Revision, QuoteCommand } from '../api/quoteHistory'

const labels: Record<QuoteCommand, [string, string, string]> = {
  duplicate: [
    'Duplicate',
    'Confirm duplicate',
    'Create a separate quotation and keep the original unchanged.',
  ],
  accept: ['Accept quote', 'Confirm acceptance', 'Record acceptance of these terms for this revision.'],
  convert: [
    'Convert to application',
    'Confirm conversion',
    'Create an application from this accepted revision.',
  ],
  reprice: [
    'Reprice quote',
    'Confirm repricing',
    'Calculate a new revision using the applicable published pricing.',
  ],
}

type Props = { row: Revision; busy: boolean; submit: (command: QuoteCommand) => void; edit: () => void }
export function QuoteActions({ row, busy, submit, edit }: Props) {
  const [command, setCommand] = useState<QuoteCommand>()
  const title = useId()
  const actions: QuoteCommand[] = ['duplicate']
  if (row.status === 'Expired') actions.push('reprice')
  if (row.input.kind === 'Full') {
    if (row.status === 'Calculated') actions.push('accept')
    if (row.status === 'Accepted') actions.push('convert')
  }
  return (
    <Stack direction="row" useFlexGap flexWrap="wrap" spacing={1}>
      {row.status === 'Calculated' && (
        <Button disabled={busy} variant="outlined" onClick={edit}>
          Revise quote
        </Button>
      )}
      {actions.map((action) => (
        <Button
          disabled={busy}
          key={action}
          variant={action === 'duplicate' ? 'outlined' : 'contained'}
          onClick={() => setCommand(action)}
        >
          {labels[action][0]}
        </Button>
      ))}
      {command && (
        <Dialog open onClose={() => setCommand(undefined)} aria-labelledby={title}>
          <DialogTitle id={title}>
            {labels[command][0]} · {row.quote.reference}
          </DialogTitle>
          <DialogContent>
            <Typography>{labels[command][2]}</Typography>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setCommand(undefined)}>Cancel</Button>
            <Button
              disabled={busy}
              variant="contained"
              onClick={() => {
                setCommand(undefined)
                submit(command)
              }}
            >
              {labels[command][1]}
            </Button>
          </DialogActions>
        </Dialog>
      )}
    </Stack>
  )
}
