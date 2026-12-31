import { useRef, useState, type ReactNode } from 'react'
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
} from '@mui/material'
import { labels, type Action, type Decision } from '../api/approvalActions'
import { needsAmount, validAmount, validDescription, type Approval } from '../api/approvals'

type Props = {
  row: Approval
  action: Action
  maximum: number
  busy: boolean
  error: string
  children: ReactNode
  decide: (decision: Decision) => void
  cancel: () => void
}

const currency = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
export function DecisionDialog({ row, action, maximum, busy, error, children, decide, cancel }: Props) {
  const [reason, setReason] = useState('')
  const [description, setDescription] = useState(row.description)
  const [amount, setAmount] = useState(row.amount?.toString() ?? '')
  const [attempted, setAttempted] = useState(false)
  const descriptionInput = useRef<HTMLInputElement>(null)
  const amountInput = useRef<HTMLInputElement>(null)
  const reasonInput = useRef<HTMLInputElement>(null)
  const editing = action === 'resubmit'
  const monetary = editing && (needsAmount(row.transaction) || row.amount !== null)
  const invalidDescription = editing && !validDescription(description)
  const invalidAmount = monetary && (!validAmount(amount.trim()) || Number(amount) > maximum)
  const required = action === 'reject'
  const invalidReason = (required || !!reason.trim()) && !validDescription(reason)

  function confirm() {
    if (busy) return
    setAttempted(true)
    if (invalidDescription) return descriptionInput.current?.focus()
    if (invalidAmount) return amountInput.current?.focus()
    if (invalidReason) return reasonInput.current?.focus()
    decide({
      id: row.id,
      revision: row.revision,
      action,
      ...(reason.trim() && { reason: reason.trim() }),
      ...(editing && { description: description.trim(), amount: monetary ? Number(amount) : null }),
    })
  }

  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      aria-labelledby="decision-title"
      onClose={() => {
        if (!busy) cancel()
      }}
    >
      <DialogTitle id="decision-title">{labels[action].button} request</DialogTitle>
      <DialogContent>
        <Stack spacing={2.5}>
          {children}
          {editing && (
            <TextField
              label="Description"
              required
              inputRef={descriptionInput}
              disabled={busy}
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              error={attempted && invalidDescription}
              helperText={
                attempted && invalidDescription ? 'Enter a description of 1 to 500 characters.' : undefined
              }
            />
          )}
          {monetary && (
            <TextField
              label="Amount (£)"
              required
              inputRef={amountInput}
              disabled={busy}
              value={amount}
              slotProps={{ htmlInput: { inputMode: 'decimal' } }}
              onChange={(event) => setAmount(event.target.value)}
              error={attempted && invalidAmount}
              helperText={
                'Enter a positive amount up to ' +
                currency.format(maximum) +
                ' with up to two decimal places.'
              }
            />
          )}
          <TextField
            label={required ? 'Reason' : 'Reason (optional)'}
            required={required}
            disabled={busy}
            inputRef={reasonInput}
            value={reason}
            onChange={(event) => setReason(event.target.value)}
            error={attempted && invalidReason}
            helperText={
              attempted && invalidReason
                ? 'Enter a reason of 1 to 500 characters.'
                : 'Use synthetic data only.'
            }
          />
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions sx={{ flexWrap: 'wrap' }}>
        <Button disabled={busy} onClick={cancel}>
          Cancel
        </Button>
        <Button
          variant="contained"
          color={required || action === 'withdraw' ? 'error' : 'primary'}
          disabled={busy}
          onClick={confirm}
        >
          {labels[action].confirm}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
