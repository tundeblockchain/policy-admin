import { Alert, Checkbox, FormControlLabel, Stack, Typography } from '@mui/material'
import type { Field, Preview, Visible } from '../api/questionnaires'
import type { DisclosureInput } from '../api/disclosures'
import { sameField } from '../state/disclosureForm'
import { SyntheticAnswer } from './SyntheticAnswer'

type Props = {
  fields: Field[]
  preview: Preview
  input: DisclosureInput
  change: (key: Visible, values: string[], immediate: boolean) => void
  confirm: (next: DisclosureInput) => void
  needsCheck: boolean
}
export function DisclosureQuestions({ fields, preview, input, change, confirm, needsCheck }: Props) {
  const byCode = new Map(fields.map((field) => [field.code, field]))
  // Partial answers can be saved, but the applicant cannot confirm an incomplete form.
  const incomplete = needsCheck || preview.issues.length > 0
  return (
    <>
      {preview.visible.map((key) => {
        const field = byCode.get(key.fieldCode)
        if (!field) return null
        const problem =
          !needsCheck &&
          preview.issues.find((issue) => issue.code === key.fieldCode && issue.occurrence === key.occurrence)
        const answers = input.answers.find((answer) => sameField(key, answer))?.values ?? []
        return (
          <Stack key={JSON.stringify(key)} spacing={0.5}>
            {field.kind === 'Attachment' ? (
              <Alert severity="info">
                {field.label} requires an attachment. Evidence uploads are not available here.
              </Alert>
            ) : (
              <SyntheticAnswer
                field={field}
                occurrence={key.occurrence}
                values={answers}
                change={(values, immediate) => change(key, values, immediate)}
              />
            )}
            {problem && (
              <Typography color="error" variant="body2">
                {problem.kind === 'Required'
                  ? 'An answer is required before submission.'
                  : 'Check the format of this answer.'}
              </Typography>
            )}
          </Stack>
        )
      })}
      {needsCheck && (
        <Typography role="status">
          Update preview to check your answers and reveal follow-up questions.
        </Typography>
      )}
      {!needsCheck && preview.issues.some((issue) => issue.kind === 'ExpansionLimit') && (
        <Alert severity="error">Reduce the number of repeated records and update preview.</Alert>
      )}
      <FormControlLabel
        disabled={incomplete}
        label="The applicant has declared these answers complete and accurate."
        control={
          <Checkbox
            checked={input.declared}
            onChange={(e) => confirm({ ...input, declared: e.target.checked })}
          />
        }
      />
      <FormControlLabel
        disabled={incomplete}
        label="The applicant has consented to the use of these answers for underwriting."
        control={
          <Checkbox
            checked={input.consented}
            onChange={(e) => confirm({ ...input, consented: e.target.checked })}
          />
        }
      />
    </>
  )
}
