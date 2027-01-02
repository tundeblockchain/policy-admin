import { TermEditor } from './TermEditor'
import { UnderwritingInputs } from './UnderwritingInputs'
import { fileError } from '../api/evidenceFiles'
import type { Term } from '../api/underwriting'
import { useState } from 'react'
import { Button, Stack, TextField, Typography } from '@mui/material'
import { AssessmentOutcome } from '../api/disclosures'
import { WorkAction as Action, type ActionInput, type WorkSummary } from '../api/underwriting'
import type { QuoteInput } from '../api/quotes'
import { actions, categories, outcomes, type Selection } from '../state/underwritingLabels'
import { focusHeading } from '../utils/focusHeading'
import { QuestionSelect } from './QuestionSelect'
import { LoadingEditor, newLoading, toLoading, validLoading } from './LoadingEditor'
import { ActionDetails } from './UnderwritingHistory'

type Props = {
  data: WorkSummary
  selection: Selection
  illness: QuoteInput['criticalIllness']
  busy: boolean
  cancel: () => void
  save: (input: ActionInput) => void
}
const choices = [
  AssessmentOutcome.Standard,
  AssessmentOutcome.Rated,
  AssessmentOutcome.Excluded,
  AssessmentOutcome.Postponed,
  AssessmentOutcome.Declined,
].map((value) => ({ value: String(value), label: outcomes[value] }))
const reasonCharacterLimit = 500

export function UnderwritingForm({ data, selection, illness, busy, cancel, save }: Props) {
  const { action, life, relatedRevision } = selection
  const [category, choose] = useState('')
  const [dueDate, schedule] = useState('')
  const [reason, explain] = useState('')
  const [consent, confirm] = useState(false)
  const [decision, decide] = useState('')
  const [rows, change] = useState([newLoading(1)])
  const [terms, setTerms] = useState<Term[]>([])
  const [uid, assign] = useState('')
  const [file, pick] = useState<File>()
  const excluded = decision === String(AssessmentOutcome.Excluded)
  const rated = decision === String(AssessmentOutcome.Rated)
  const needsReason = ![Action.Claim, Action.Offer, Action.Accept, Action.Attach].includes(action)
  const evidence = data.evidence.find((e) => e.revision === relatedRevision)
  const proposal = data.history.find(
    (h) => h.revision === relatedRevision && h.kind === Action.PendingDecision,
  )
  const invalid =
    (action === Action.Attach && (!file || !!fileError(file, data.maximumBytes))) ||
    (action === Action.Reassign && !uid) ||
    (excluded && (!terms.length || terms.some((t) => !t.reason.trim())))
  function submit() {
    if (invalid) return
    if (rated && !rows.every(validLoading)) return
    const input: ActionInput = { life, relatedRevision }
    if (action === Action.Attach) input.file = file
    if (action === Action.Reassign) input.assigneeUid = uid
    if (needsReason) input.reason = reason.trim()
    if (action === Action.Accept) input.consent = consent
    if (action === Action.Request) {
      input.category = Number(category)
      input.dueDate = dueDate
    }
    if (action === Action.Decide && life) {
      input.outcome = Number(decision)
      if (excluded) input.terms = terms.map((t) => ({ ...t, reason: t.reason.trim() }))
      if (rated) input.loadings = rows.map((row) => toLoading(row, life))
    }
    save(input)
  }
  return (
    <Stack
      component="form"
      spacing={2}
      onSubmit={(event) => {
        event.preventDefault()
        submit()
      }}
    >
      <Typography variant="h3" tabIndex={-1} ref={focusHeading}>
        {actions[action]}
        {life ? ' · Life ' + life : ''}
      </Typography>
      <Stack component="fieldset" disabled={busy} spacing={2} sx={{ border: 0, p: 0, minWidth: 0 }}>
        {evidence && (
          <Typography>
            Life {evidence.life} · {categories[evidence.category]} · {evidence.reason}
          </Typography>
        )}
        {proposal && <ActionDetails item={proposal} />}
        <UnderwritingInputs
          {...{
            action,
            data,
            category,
            choose,
            dueDate,
            schedule,
            consent,
            confirm,
            uid,
            assign,
            file,
            pick,
          }}
        />
        {action === Action.Decide && (
          <>
            <QuestionSelect required label="Decision" value={decision} change={decide} options={choices} />
            {excluded && life && <TermEditor illness={illness} life={life} terms={terms} change={setTerms} />}
            {rated && <LoadingEditor illness={illness} rows={rows} change={change} />}
          </>
        )}
        {needsReason && (
          <TextField
            required
            label="Reason"
            slotProps={{ htmlInput: { maxLength: reasonCharacterLimit } }}
            value={reason}
            onChange={(e) => explain(e.target.value)}
          />
        )}
        <Stack direction="row" spacing={1}>
          <Button
            type="submit"
            variant="contained"
            disabled={
              busy ||
              invalid ||
              (action === Action.Accept && !consent) ||
              (needsReason && !reason.trim()) ||
              (rated && !rows.every(validLoading))
            }
          >
            Confirm {actions[action].toLowerCase()}
          </Button>
          <Button disabled={busy} onClick={cancel}>
            Cancel
          </Button>
        </Stack>
      </Stack>
    </Stack>
  )
}
