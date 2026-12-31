import { useState } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import type { Comparison, Choices, Proposal } from '../api/customerMerge'
import { MergeFields } from './MergeFields'
import { focusHeading } from '../utils/focusHeading'

type Props = { comparison: Comparison; submit: (proposal: Proposal) => void; busy: boolean }
export function MergeProposal({ comparison, submit, busy }: Props) {
  const [choices, setChoices] = useState<Choices>({})
  const [preview, setPreview] = useState(false)
  const { survivor, duplicate, fields, survivorRevision, duplicateRevision } = comparison
  const complete = fields.every((field) => choices[field])
  function send() {
    if (!complete || busy || !preview) return
    submit({
      survivor: survivor.reference,
      duplicate: duplicate.reference,
      survivorRevision,
      duplicateRevision,
      choices,
    })
  }
  return (
    <Stack spacing={2}>
      <Typography key={String(preview)} variant="h2" component="h3" tabIndex={-1} ref={focusHeading}>
        {preview ? 'Merge preview' : 'Choose values to keep'}
      </Typography>
      <MergeFields
        comparison={comparison}
        choices={choices}
        select={preview ? undefined : (field, source) => setChoices({ ...choices, [field]: source })}
      />
      {preview ? (
        <>
          <Typography>The duplicate will be archived only after independent approval.</Typography>
          <Button disabled={busy} onClick={() => setPreview(false)}>
            Edit choices
          </Button>
          <Button disabled={busy} variant="contained" onClick={send}>
            Submit for approval
          </Button>
        </>
      ) : (
        <Button disabled={!complete} variant="contained" onClick={() => setPreview(true)}>
          Preview merge
        </Button>
      )}
    </Stack>
  )
}
