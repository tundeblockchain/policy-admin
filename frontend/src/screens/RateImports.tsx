import { useState } from 'react'
import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import type { RateClient } from '../api/rateClient'
import type { Result, Upload } from '../api/rates'
import { useConfiguration } from '../state/useConfiguration'
import { RateFields } from '../components/RateFields'
import { RateHistory, RateResults } from '../components/RateResults'
import { gradients } from '../styles/theme'
const initial = { productVersionId: '', effectiveFrom: '', effectiveTo: '', file: undefined }
import type { PublicationClient } from '../api/publicationClient'
type Props = { client: RateClient; publications?: PublicationClient }
export function RateImports({ client, publications }: Props) {
  const { mount, retry, data, setData, busy, run, failure, setFailure, reload } = useConfiguration(
    client.fetchRates,
  )
  const [input, setInput] = useState<Omit<Upload, 'file'> & { file?: File }>(initial)
  const [preview, setPreview] = useState<Result>()
  const [fileKey, setFileKey] = useState(0)
  const save = !!preview && !preview.errors.length && !preview.rateVersionId
  function submit() {
    if (!data || !input.file) return
    const upload = { ...input, file: input.file }
    setPreview(undefined)
    void run(
      (signal) => client.importRates(upload, save, signal),
      (result) => {
        setPreview(result)
        if (!result.rateVersionId) return
        const rate = {
          rateVersionId: result.rateVersionId,
          rowCount: result.rowCount,
          productVersionId: input.productVersionId,
          effectiveFrom: input.effectiveFrom,
          effectiveTo: input.effectiveTo || null,
          status: 'Draft',
        }
        setData((current) => current && { ...current, rates: [rate, ...current.rates] })
        setInput(initial)
        setFileKey(fileKey + 1)
      },
    )
  }
  return (
    <Stack ref={mount} key={retry} sx={{ mt: 3 }} spacing={3}>
      <Stack component={Paper} spacing={1} sx={{ background: gradients.welcome, color: 'white', p: 3 }}>
        <Typography variant="h2">Import annual rates</Typography>
        <Typography>
          Preview a synthetic CSV or Excel file before saving a draft. Drafts stay outside live quotations.
        </Typography>
      </Stack>
      {!data ? (
        failure ? (
          <Alert severity="error" action={<Button onClick={reload}>Retry</Button>}>
            {failure}
          </Alert>
        ) : (
          <p role="status">Loading rates…</p>
        )
      ) : (
        <>
          {!data.versions.length ? (
            <Alert severity="info">Create a product version before importing rates.</Alert>
          ) : (
            <Paper sx={{ p: { xs: 2, md: 3 } }}>
              <form
                onSubmit={(event) => {
                  event.preventDefault()
                  submit()
                }}
              >
                <Stack
                  component="fieldset"
                  disabled={busy}
                  sx={{ border: 0, p: 0, m: 0, minWidth: 0 }}
                  spacing={3}
                >
                  <RateFields
                    key={fileKey}
                    versions={data.versions}
                    input={input}
                    change={(value) => {
                      setFailure(undefined)
                      setPreview(undefined)
                      setInput(value)
                    }}
                  />
                  {failure && <Alert severity="error">{failure}</Alert>}
                  {preview && <RateResults result={preview} />}
                  <Button
                    type="submit"
                    disabled={busy || !input.file}
                    variant="contained"
                    sx={{ alignSelf: 'start' }}
                  >
                    {busy ? 'Checking…' : save ? 'Save rate draft' : 'Preview rates'}
                  </Button>
                </Stack>
              </form>
            </Paper>
          )}
          <RateHistory
            rates={data.rates}
            publications={publications}
            submitted={(id) => {
              setData(
                (current) =>
                  current && {
                    ...current,
                    rates: current.rates.map((rate) =>
                      rate.rateVersionId === id ? { ...rate, status: 'Pending' } : rate,
                    ),
                  },
              )
            }}
          />
        </>
      )}
    </Stack>
  )
}
