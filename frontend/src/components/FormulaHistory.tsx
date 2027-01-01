import { useCallback, useState } from 'react'
import { Link } from 'react-router'
import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import type { Formula, Batch } from '../api/formulas'
import type { Version } from '../api/products'
import type { FormulaPublicationClient } from '../api/formulaPublicationClient'
import { useConfiguration } from '../state/useConfiguration'
import { reference } from '../utils/questionnaireReferences'
import { formatDate } from '../utils/productForm'
import { FormulaValues } from './FormulaValues'
import { FormulaSubmission } from './FormulaSubmission'

type Props = {
  formulas: Formula[]
  batches: Batch[]
  busy: boolean
  open: (id: string) => void
  product: Version
  approvals?: FormulaPublicationClient
  canSubmit?: boolean
}

function HistoryHeading({ date, reference }: { date: string; reference: string }) {
  return (
    <Stack
      direction={{ xs: 'column', md: 'row' }}
      sx={{ justifyContent: 'space-between', gap: 0.5, alignItems: { md: 'center' } }}
    >
      <Typography component="h3" variant="subtitle1" sx={{ fontWeight: 700 }}>
        {formatDate(date)}
      </Typography>
      <Typography variant="caption" color="text.secondary">
        {reference}
      </Typography>
    </Stack>
  )
}

export function FormulaHistory({
  formulas,
  batches,
  busy,
  open,
  product,
  approvals,
  canSubmit = false,
}: Props) {
  // Fetch evidence once for the whole library. Failed scenarios alone never qualify a formula.
  const load = useCallback(
    async (signal: AbortSignal) => {
      if (!approvals) return
      const [rows, evidence] = await Promise.all([
        approvals.list(signal),
        canSubmit ? approvals.evidence(signal) : new Set<string>(),
      ])
      return { rows, evidence }
    },
    [approvals, canSubmit],
  )
  const { mount, retry, data, failure, run, reload, busy: submitting } = useConfiguration(load)
  const [active, setActive] = useState('')
  const [saved, setSaved] = useState(false)
  return (
    <Stack ref={mount} key={retry} spacing={2} sx={{ overflowWrap: 'anywhere' }}>
      <Stack direction="row" alignItems="center" justifyContent="space-between" useFlexGap flexWrap="wrap">
        <Typography variant="h2">Formula versions</Typography>
        {approvals && (
          <Button component={Link} to="/approvals?queue=formulas">
            View formula approvals
          </Button>
        )}
      </Stack>
      {saved && (
        <Alert role="status" severity="success">
          Formula submitted for approval.
        </Alert>
      )}
      {approvals && !data && !failure && <p role="status">Checking formula approvals…</p>}
      {failure && !data && (
        <Alert severity="error" action={<Button onClick={reload}>Refresh</Button>}>
          {failure}
        </Alert>
      )}
      {!formulas.length && <Typography>No saved formulas yet.</Typography>}
      {formulas.map((f) => (
        <Stack
          key={f.formulaVersionId}
          component={Paper}
          role="article"
          aria-label={reference('FRM', f.formulaVersionId)}
          spacing={2}
          sx={{ p: 2 }}
        >
          <HistoryHeading date={f.dateModified} reference={reference('FRM', f.formulaVersionId)} />
          <FormulaValues formula={f} />
          {data && approvals && (
            <FormulaSubmission
              id={f.formulaVersionId}
              product={product}
              latest={data.rows.find((row) => row.versionId === f.formulaVersionId)}
              eligible={data.evidence.has(f.formulaVersionId)}
              canSubmit={canSubmit}
              busy={busy || submitting}
              failure={f.formulaVersionId === active ? failure : undefined}
              submit={(input) => {
                setActive(f.formulaVersionId)
                setSaved(false)
                void run(
                  (signal) => approvals.submit(input, signal),
                  () => {
                    setSaved(true)
                    reload()
                  },
                )
              }}
            />
          )}
        </Stack>
      ))}
      <Typography variant="h2">Previous comparisons</Typography>
      {!batches.length && <Typography>No saved comparisons yet.</Typography>}
      {batches.map((b) => (
        <Stack key={b.batchId} component={Paper} sx={{ p: 2 }}>
          <HistoryHeading date={b.dateModified} reference={reference('CMP', b.batchId)} />
          <Button disabled={busy || submitting} onClick={() => open(b.batchId)} sx={{ alignSelf: 'start' }}>
            View comparison
          </Button>
        </Stack>
      ))}
    </Stack>
  )
}
