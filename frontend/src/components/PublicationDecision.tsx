import { useId, useRef, useState } from 'react'
import {
  Alert,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import { labels } from '../api/approvalActions'
import { QuestionnaireReferences } from './QuestionnaireReferences'
import type { Review, Command } from '../api/publications'
import { formatDate } from '../utils/productForm'
import type { Decision } from '../api/publicationClient'
import { reference } from '../utils/questionnaireReferences'

type Props = {
  row: Review
  action: Command
  busy: boolean
  failure?: string
  cancel: () => void
  save: (decision: Decision) => void
}
export function PublicationDecision({ row, action, busy, failure, cancel, save }: Props) {
  const id = useId()
  const field = useRef<HTMLInputElement>(null)
  const [reason, setReason] = useState('')
  const [attempted, setAttempted] = useState(false)
  const required = action === 'reject'
  const invalid = required && !reason.trim()
  function submit() {
    if (busy) return
    setAttempted(true)
    if (invalid) return field.current?.focus()
    save({ id: row.id, revision: row.revision, action, reason: reason.trim() || null })
  }
  return (
    <Dialog open fullWidth aria-labelledby={id} onClose={busy ? undefined : cancel}>
      <form
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          submit()
        }}
      >
        <DialogTitle id={id}>{labels[action].confirm}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1, overflowWrap: 'anywhere' }}>
            {row.kind === 'Questionnaire' ? (
              <>
                <QuestionnaireReferences row={row} />
                {action === 'approve' && (
                  <Alert severity="info">Approval publishes these two saved versions together.</Alert>
                )}
              </>
            ) : (
              <Typography>
                {row.kind} version{' '}
                {reference(
                  row.kind === 'Formula' ? 'FRM' : row.kind === 'Rate' ? 'RAT' : 'PRD',
                  row.versionId,
                )}
              </Typography>
            )}
            {action === 'approve' && row.kind !== 'Questionnaire' && (
              <Alert severity="info">
                Approval publishes this version from {formatDate(row.effectiveFrom)}. Any preceding open-ended{' '}
                {row.kind === 'Formula'
                  ? 'formula for this product'
                  : row.rate
                    ? 'rate version for this product'
                    : 'product version and its open-ended rates and formulas'}{' '}
                will end on that date. Existing valid quotes and issued terms stay unchanged. New quotes
                require a published product, rates and formula for the proposed start date.
              </Alert>
            )}
            <TextField
              label="Reason"
              value={reason}
              required={required}
              disabled={busy}
              inputRef={field}
              onChange={(e) => setReason(e.target.value)}
              error={attempted && invalid}
              helperText={attempted && invalid ? 'Enter a reason for rejection.' : undefined}
            />
            {failure && <Alert severity="error">{failure}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button disabled={busy} onClick={cancel}>
            Cancel
          </Button>
          <Button variant="contained" type="submit" disabled={busy}>
            {labels[action].confirm}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}
