import { TextField, Typography, FormControlLabel, Checkbox } from '@mui/material'
import { WorkAction as Action, type WorkSummary } from '../api/underwriting'
import { acceptedTypes, fileError } from '../api/evidenceFiles'
import { categories, options } from '../state/underwritingLabels'
import { QuestionSelect } from './QuestionSelect'

type Props = {
  action: Action
  data: WorkSummary
  category: string
  choose: (value: string) => void
  dueDate: string
  schedule: (value: string) => void
  consent: boolean
  confirm: (value: boolean) => void
  uid: string
  assign: (value: string) => void
  file?: File
  pick: (value?: File) => void
}
const bytesPerMiB = 1024 * 1024
export function UnderwritingInputs({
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
}: Props) {
  switch (action) {
    case Action.Request:
      return (
        <>
          <QuestionSelect
            required
            label="Evidence category"
            value={category}
            change={choose}
            options={options(categories)}
          />
          <TextField
            required
            label="Due date"
            type="date"
            slotProps={{ inputLabel: { shrink: true } }}
            value={dueDate}
            onChange={(e) => schedule(e.target.value)}
          />
        </>
      )
    case Action.Attach: {
      const problem = file && fileError(file, data.maximumBytes)
      return (
        <TextField
          type="file"
          label="Evidence file"
          slotProps={{
            inputLabel: { shrink: true },
            htmlInput: { accept: acceptedTypes, 'aria-required': true },
          }}
          onChange={(e) => pick(e.target instanceof HTMLInputElement ? e.target.files?.[0] : undefined)}
          error={!!problem}
          helperText={
            problem ??
            'PDF, PNG or JPEG up to ' + data.maximumBytes / bytesPerMiB + ' MiB. Record receipt separately.'
          }
        />
      )
    }
    case Action.Reassign:
      return (
        <QuestionSelect
          required
          label="Underwriter"
          value={uid}
          change={assign}
          options={data.assignees.map((a) => ({ value: a.uid, label: a.displayName }))}
        />
      )
    case Action.Accept:
      return (
        <FormControlLabel
          label="All applicants have agreed to these terms."
          control={<Checkbox required checked={consent} onChange={(e) => confirm(e.target.checked)} />}
        />
      )
    case Action.Renew:
      return (
        <Typography>
          Renew the expired offer on unchanged terms. Confirm applicant consent again before acceptance.
        </Typography>
      )
    case Action.Offer:
      return <Typography>Create an offer for the current submission using the assessed terms.</Typography>
    case Action.Claim:
      return <Typography>Assign this submission to yourself for assessment.</Typography>
    case Action.Review:
      return <Typography>Confirm this evidence is still required after the amendment.</Typography>
    case Action.Approve:
    case Action.Decide:
    case Action.Receive:
    case Action.Remind:
    case Action.PendingDecision:
      return null
  }
}
