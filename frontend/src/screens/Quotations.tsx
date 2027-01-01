import { useCallback, useRef, useState } from 'react'
import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import type { QuoteClient } from '../api/quoteClient'
import type { Quote, QuoteInput } from '../api/quotes'
import { ConfigurationFailure } from '../api/configurationRequest'
import { QuoteFields } from '../components/QuoteFields'
import { QuoteResult } from '../components/QuoteResult'
import { blankLife, blankQuote, quoteInput } from '../state/quoteForm'
import { gradients } from '../styles/theme'
import { focusHeading } from '../utils/focusHeading'
import { Link, useSearchParams } from 'react-router'
import { SavedQuotes } from './SavedQuotes'

type Props = { client: QuoteClient; customers?: CustomerClient; breakdown: boolean }
export function Quotations(props: Props) {
  const [params] = useSearchParams()
  if (params.has('quote') || params.get('view') === 'saved')
    return <SavedQuotes {...props} reference={params.get('quote')} />
  return <QuoteCalculator {...props} />
}
function QuoteCalculator({ client, customers, breakdown }: Props) {
  const [kind, choose] = useState<QuoteInput['kind']>('Quick')
  const [values, setValues] = useState(blankQuote)
  const [result, setResult] = useState<{ quote: Quote; input: QuoteInput }>()
  const [failure, setFailure] = useState('')
  const [busy, setBusy] = useState(false)
  const pending = useRef<AbortController | null>(null)
  const mount = useCallback(() => () => pending.current?.abort(), [])
  const input = quoteInput(values, kind)
  function switchKind(next: QuoteInput['kind']) {
    if (kind === next || busy) return
    // Clear personal details before switching between anonymous and linked pricing.
    setValues({ ...values, first: blankLife, second: blankLife })
    setFailure('')
    choose(next)
  }
  async function calculate() {
    if (!input || pending.current || (kind === 'Full' && !customers)) return
    const controller = new AbortController()
    pending.current = controller
    setBusy(true)
    setFailure('')
    try {
      const quote = await client.calculate(input, controller.signal)
      if (!controller.signal.aborted) setResult({ quote, input })
    } catch (error) {
      if (!controller.signal.aborted)
        setFailure(error instanceof ConfigurationFailure ? error.message : 'Could not confirm the quotation.')
    } finally {
      pending.current = null
      if (!controller.signal.aborted) setBusy(false)
    }
  }
  return (
    <Stack spacing={3} ref={mount} sx={{ mt: 3 }}>
      <Stack direction="row" spacing={1}>
        <Button component={Link} variant="outlined" to="/quotes?view=saved">
          Saved quotes
        </Button>
        {result && (
          <Button component={Link} to={'/quotes?quote=' + result.quote.reference}>
            Open Quote 360°
          </Button>
        )}
      </Stack>
      {result ? (
        <QuoteResult
          {...result}
          breakdown={breakdown}
          reset={() => {
            setResult(undefined)
            setValues(blankQuote)
          }}
        />
      ) : (
        <>
          <Stack component={Paper} spacing={1} sx={{ p: 3, background: gradients.welcome, color: 'white' }}>
            <Typography variant="h2">Level Term Assurance</Typography>
            <Typography>
              Prices use the published product, rates and formula for the proposed start date.
            </Typography>
          </Stack>
          <Stack component={Paper} sx={{ p: { xs: 2, md: 3 } }} spacing={2.5}>
            <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1}>
              {(['Quick', 'Full'] as const).map((mode) =>
                mode === 'Full' && !customers ? null : (
                  <Button
                    key={mode}
                    variant={kind === mode ? 'contained' : 'outlined'}
                    disabled={busy}
                    aria-pressed={kind === mode}
                    onClick={() => switchKind(mode)}
                  >
                    {mode} quote
                  </Button>
                ),
              )}
            </Stack>
            <Typography color="text.secondary">
              {kind === 'Quick'
                ? 'Get an indicative premium without registering a customer.'
                : 'Link each life to a customer. The calculation uses their recorded date of birth.'}
            </Typography>
            <form
              onSubmit={(event) => {
                event.preventDefault()
                if (event.target === event.currentTarget) void calculate()
              }}
            >
              <Stack
                component="fieldset"
                spacing={3}
                disabled={busy}
                sx={{ border: 0, m: 0, p: 0, minWidth: 0 }}
              >
                <QuoteFields
                  values={values}
                  customers={kind === 'Full' ? customers : undefined}
                  change={(next) => {
                    setFailure('')
                    setValues(next)
                  }}
                />
                {failure && (
                  <Alert severity="error" ref={focusHeading} tabIndex={-1}>
                    {failure}
                  </Alert>
                )}
                <Button
                  variant="contained"
                  disabled={busy || !input}
                  type="submit"
                  sx={{ alignSelf: 'start' }}
                >
                  {busy ? 'Calculating…' : 'Calculate quote'}
                </Button>
              </Stack>
            </form>
          </Stack>
        </>
      )}
    </Stack>
  )
}
