import { useId, useState } from 'react'
import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import type { Revision } from '../api/quoteHistory'
import { QuoteStatus, QuoteCommand, type SimpleCommand } from '../api/quoteCodes'

const labels: Record<SimpleCommand, [string, string, string]> = {
  [QuoteCommand.Duplicate]: [
    'Duplicate',
    'Confirm duplicate',
    'Create a separate quotation and keep the original unchanged.',
  ],
  [QuoteCommand.Accept]: [
    'Accept quote',
    'Confirm acceptance',
    'Record acceptance of these terms for this revision.',
  ],
  [QuoteCommand.Convert]: [
    'Convert to application',
    'Confirm conversion',
    'Create an application from this accepted revision.',
  ],
  [QuoteCommand.Reprice]: [
    'Reprice quote',
    'Confirm repricing',
    'Calculate a new revision using the applicable published pricing.',
  ],
}

type Props = { row: Revision; busy: boolean; submit: (command: SimpleCommand) => void; edit: () => void }
export function QuoteActions({ row, busy, submit, edit }: Props) {
  const [command, setCommand] = useState<SimpleCommand>()
  const title = useId()
  const actions: SimpleCommand[] = [QuoteCommand.Duplicate]
  if (row.status === QuoteStatus.Expired) actions.push(QuoteCommand.Reprice)
  if (row.input.kind === 'Full') {
    if (row.status === QuoteStatus.Calculated) actions.push(QuoteCommand.Accept)
    if (row.status === QuoteStatus.Accepted) actions.push(QuoteCommand.Convert)
  }
  return (
    <Stack direction="row" useFlexGap flexWrap="wrap" spacing={1}>
      {row.status === QuoteStatus.Calculated && (
        <Button disabled={busy} variant="outlined" onClick={edit}>
          Revise quote
        </Button>
      )}
      {actions.map((action) => (
        <Button
          disabled={busy}
          key={action}
          variant={action === QuoteCommand.Duplicate ? 'outlined' : 'contained'}
          onClick={() => setCommand(action)}
        >
          {labels[action][0]}
        </Button>
      ))}
      {command !== undefined && (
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
