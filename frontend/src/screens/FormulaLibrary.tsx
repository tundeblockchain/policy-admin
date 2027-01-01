import { useCallback, useState } from 'react'
import { Alert, Button, Stack } from '@mui/material'
import type { FormulaClient } from '../api/formulaClient'
import type { Version } from '../api/products'
import type { RateSummary } from '../api/rates'
import type { Detail } from '../api/simulationDetail'
import { useConfiguration } from '../state/useConfiguration'
import { FormulaEditor } from '../components/FormulaEditor'
import { ScenarioBatch } from '../components/ScenarioBatch'
import { PremiumBreakdown } from '../components/PremiumBreakdown'
import { FormulaHistory } from '../components/FormulaHistory'
import type { FormulaPublicationClient } from '../api/formulaPublicationClient'
export type FormulaProps = {
  client: FormulaClient
  approvals?: FormulaPublicationClient
  canSubmit?: boolean
}
export function FormulaLibrary({
  client,
  product,
  rates,
  ...approval
}: FormulaProps & { product: Version; rates: RateSummary[] }) {
  const id = product.productVersionId
  const load = useCallback((signal: AbortSignal) => client.fetchLibrary(id, signal), [client, id])
  const { mount, retry, data, setData, busy, run, failure, reload, setFailure } = useConfiguration(load)
  const [mode, setMode] = useState<'editor' | 'simulate' | 'history'>('history')
  const [saved, setSaved] = useState(false)
  const [result, setResult] = useState<Detail>()
  function navigate(next: typeof mode) {
    setFailure(undefined)
    setSaved(false)
    setResult(undefined)
    setMode(next)
  }
  return (
    <Stack key={retry} ref={mount} spacing={2}>
      {failure && (
        <Alert severity="error" action={!data && <Button onClick={reload}>Retry</Button>}>
          {failure}
        </Alert>
      )}
      {saved && (
        <Alert role="status" severity="success">
          Formula saved.
        </Alert>
      )}
      {!data && !failure && <p role="status">Loading formulas…</p>}
      {data && (
        <>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            {mode === 'history' && !result ? (
              <>
                <Button disabled={busy} variant="contained" onClick={() => navigate('editor')}>
                  New formula
                </Button>
                <Button
                  variant="outlined"
                  disabled={busy || !rates.length || !data.formulas.length}
                  onClick={() => navigate('simulate')}
                >
                  Compare premiums
                </Button>
              </>
            ) : (
              <Button disabled={busy} onClick={() => navigate('history')}>
                Back to formulas
              </Button>
            )}
          </Stack>
          {result ? (
            <PremiumBreakdown detail={result} formulas={data.formulas} />
          ) : mode === 'editor' ? (
            <FormulaEditor
              defaults={data.defaults}
              busy={busy}
              save={(input) =>
                void run(
                  (signal) => client.saveFormula(input, signal),
                  (f) => {
                    setData({ ...data, formulas: [f, ...data.formulas] })
                    navigate('history')
                    setSaved(true)
                  },
                )
              }
            />
          ) : mode === 'simulate' ? (
            <ScenarioBatch
              maxScenarios={data.maxScenarios}
              product={product}
              rates={rates}
              formulas={data.formulas}
              busy={busy}
              compare={(input) =>
                void run(
                  (signal) => client.compare(input, signal),
                  (detail) => {
                    setData({ ...data, batches: [detail.batch, ...data.batches] })
                    setResult(detail)
                  },
                )
              }
            />
          ) : (
            <>
              {!rates.length && (
                <Alert severity="info">Import rates for this product to compare premiums.</Alert>
              )}
              <FormulaHistory
                product={product}
                {...approval}
                {...data}
                busy={busy}
                open={(batchId) => void run((signal) => client.fetchBatch(id, batchId, signal), setResult)}
              />
            </>
          )}
        </>
      )}
    </Stack>
  )
}
