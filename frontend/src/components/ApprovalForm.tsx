import { useRef, useState } from 'react'
import { Button, Paper, Stack, TextField, Typography } from '@mui/material'
import {
  isTransaction,
  transactions,
  needsAmount,
  validAmount,
  validDescription,
  type Proposal,
  type Transaction,
} from '../api/approvals'

const money = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
type Props = { maximum?: number; busy: boolean; submit: (proposal: Proposal) => void }

export function ApprovalForm({ maximum, busy, submit }: Props) {
  const [transaction, setTransaction] = useState<Transaction>('UnderwritingDecision')
  const [description, setDescription] = useState('')
  const [amount, setAmount] = useState('')
  const [attempted, setAttempted] = useState(false)
  const descriptionInput = useRef<HTMLInputElement>(null)
  const amountInput = useRef<HTMLInputElement>(null)
  const required = needsAmount(transaction)
  const invalidDescription = !validDescription(description)
  const aboveMaximum = maximum !== undefined && Number(amount) > maximum
  const invalidAmount = required && (!validAmount(amount.trim()) || aboveMaximum)
  const hint = maximum === undefined ? 'Loading limit…' : 'Maximum ' + money.format(maximum)
  function send() {
    if (busy || maximum === undefined) return
    setAttempted(true)
    if (invalidDescription) return descriptionInput.current?.focus()
    if (invalidAmount) return amountInput.current?.focus()
    submit({ transaction, description: description.trim(), amount: required ? Number(amount) : null })
  }
  return (
    <Paper sx={{ p: 3 }}>
      <Stack
        component="form"
        spacing={2}
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          send()
        }}
      >
        <Typography component="h2" variant="h6">
          New request
        </Typography>
        <TextField
          select
          label="Transaction"
          value={transaction}
          disabled={busy}
          slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
          onChange={(e) => {
            if (isTransaction(e.target.value)) setTransaction(e.target.value)
          }}
        >
          {Object.entries(transactions)
            .filter(([id]) => id !== 'RateChange' && id !== 'ProductPublication')
            .map(([id, label]) => (
              <option key={id} value={id}>
                {label}
              </option>
            ))}
        </TextField>
        <TextField
          label="Description"
          required
          inputRef={descriptionInput}
          value={description}
          disabled={busy}
          onChange={(e) => setDescription(e.target.value)}
          error={attempted && invalidDescription}
          helperText={
            attempted && invalidDescription
              ? 'Enter a description of 1 to 500 characters.'
              : 'Use synthetic data only.'
          }
        />
        {required && (
          <TextField
            required
            label="Amount (£)"
            inputRef={amountInput}
            value={amount}
            disabled={busy}
            slotProps={{ htmlInput: { inputMode: 'decimal' } }}
            onChange={(e) => setAmount(e.target.value)}
            error={attempted && invalidAmount}
            helperText={
              attempted && invalidAmount
                ? aboveMaximum
                  ? hint
                  : 'Enter a positive GBP amount with up to two decimal places.'
                : hint
            }
          />
        )}
        <Button type="submit" variant="contained" disabled={busy}>
          Submit request
        </Button>
      </Stack>
    </Paper>
  )
}
