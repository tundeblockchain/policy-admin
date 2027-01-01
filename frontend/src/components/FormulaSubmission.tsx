import { useRef, useState } from 'react'
import { Alert, Button, Chip, Stack, TextField, Typography } from '@mui/material'
import { date, type Version } from '../api/products'
import { formatDate } from '../utils/productForm'
import type { FormulaPublication, FormulaSubmission as Submission } from '../api/formulaPublicationClient'

type Props = {
  id: string
  product: Version
  latest?: FormulaPublication
  eligible: boolean
  canSubmit: boolean
  busy: boolean
  failure?: string
  submit: (submission: Submission) => void
}
export function FormulaSubmission({
  id,
  product,
  latest,
  eligible,
  canSubmit,
  busy,
  failure,
  submit,
}: Props) {
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [attempted, attempt] = useState(false)
  const start = useRef<HTMLInputElement>(null)
  const end = useRef<HTMLInputElement>(null)
  // A successor starts exactly when the old period stops. The end date itself is excluded.
  const reservedEnd = '9999-12-31'
  const invalidFrom =
    !date(from) ||
    from === reservedEnd ||
    from < product.effectiveFrom ||
    !!(product.effectiveTo && from >= product.effectiveTo)
  const invalidTo =
    !!(to && (!date(to) || to <= from || to === reservedEnd)) ||
    !!(product.effectiveTo && (!to || to > product.effectiveTo))
  const status = latest?.status ?? 'Draft'
  const editable = canSubmit && ['Draft', 'Rejected', 'Withdrawn'].includes(status)
  function save() {
    if (busy || !editable || !eligible) return
    attempt(true)
    if (invalidFrom) return start.current?.focus()
    if (invalidTo) return end.current?.focus()
    submit({ formulaVersionId: id, effectiveFrom: from, effectiveTo: to || null })
  }

  return (
    <Stack spacing={1.5}>
      <Stack direction="row" useFlexGap spacing={1} flexWrap="wrap">
        <Chip size="small" color={status === 'Published' ? 'success' : 'default'} label={status} />
        {latest && (
          <Typography variant="body2">
            From {formatDate(latest.effectiveFrom)}
            {latest.effectiveTo && ' until ' + formatDate(latest.effectiveTo) + ' (exclusive)'}
          </Typography>
        )}
      </Stack>
      {latest?.reason && <Typography>Reason · {latest.reason}</Typography>}
      {editable &&
        (product.status !== 'Published' ? (
          <Typography variant="body2">Publish the product before submitting this formula.</Typography>
        ) : !eligible ? (
          <Typography variant="body2">
            Save a successful premium comparison for this formula before submission.
          </Typography>
        ) : (
          <Stack
            component="form"
            noValidate
            spacing={2}
            onSubmit={(event) => {
              event.preventDefault()
              save()
            }}
          >
            <Typography variant="body2">
              Use dates within the product period starting {formatDate(product.effectiveFrom)}
              {product.effectiveTo && ' and ending ' + formatDate(product.effectiveTo) + ' (exclusive)'}.
            </Typography>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField
                type="date"
                required
                fullWidth
                label="Effective from"
                value={from}
                slotProps={{ inputLabel: { shrink: true } }}
                inputRef={start}
                disabled={busy}
                onChange={(e) => setFrom(e.target.value)}
                error={attempted && invalidFrom}
                helperText={attempted && invalidFrom ? 'Choose a date within the product period.' : undefined}
              />
              <TextField
                type="date"
                fullWidth
                label="Effective to (exclusive)"
                value={to}
                slotProps={{ inputLabel: { shrink: true } }}
                inputRef={end}
                required={!!product.effectiveTo}
                disabled={busy}
                onChange={(e) => setTo(e.target.value)}
                error={attempted && invalidTo}
                helperText={
                  attempted && invalidTo ? 'Choose a later date within the product period.' : undefined
                }
              />
            </Stack>
            {failure && <Alert severity="error">{failure}</Alert>}
            <Button type="submit" variant="outlined" disabled={busy} sx={{ alignSelf: 'start' }}>
              Submit for approval
            </Button>
          </Stack>
        ))}
    </Stack>
  )
}
