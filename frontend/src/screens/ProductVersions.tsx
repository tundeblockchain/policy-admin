import { useState } from 'react'
import { Alert, Button, Chip, Paper, Stack, Typography } from '@mui/material'
import type { ProductClient } from '../api/productClient'
import { ProductEditor } from '../components/ProductEditor'
import { useConfiguration } from '../state/useConfiguration'
import { gradients } from '../styles/theme'
import { formatDate } from '../utils/productForm'
import { focusHeading } from '../utils/focusHeading'
const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
export function ProductVersions({ client }: { client: ProductClient }) {
  const { mount, retry, data, setData, failure, setFailure, reload, busy, run } = useConfiguration(
    client.fetchCatalog,
  )
  const [editing, setEditing] = useState(false)
  const [saved, setSaved] = useState(false)
  return (
    <Stack spacing={3} ref={mount} key={retry} sx={{ mt: 3 }}>
      <Stack component={Paper} spacing={1} sx={{ background: gradients.welcome, color: 'white', p: 3 }}>
        <Typography variant="h2">Level Term Assurance</Typography>
        <Typography>
          The proposed policy start date selects the applicable version. Drafts stay outside live quotations.
        </Typography>
      </Stack>
      {!data ? (
        failure ? (
          <Alert severity="error" action={<Button onClick={reload}>Retry</Button>}>
            {failure}
          </Alert>
        ) : (
          <p role="status">Loading versions…</p>
        )
      ) : editing ? (
        <ProductEditor
          defaults={data.defaults}
          busy={busy}
          failure={failure}
          cancel={() => {
            setFailure(undefined)
            setEditing(false)
          }}
          save={(draft) =>
            void run(
              (signal) => client.saveDraft(draft, signal),
              (version) => {
                setData({ ...data, versions: [version, ...data.versions] })
                setSaved(true)
                setEditing(false)
              },
            )
          }
        />
      ) : (
        <>
          {saved && (
            <Alert severity="success" role="status" ref={focusHeading} tabIndex={-1}>
              Draft saved.
            </Alert>
          )}
          <Button
            variant="contained"
            sx={{ alignSelf: 'start' }}
            onClick={() => {
              setEditing(true)
              setSaved(false)
            }}
          >
            New version
          </Button>
          {!data.versions.length && <Typography>No product versions yet.</Typography>}
          {data.versions.map((v) => (
            <Stack component={Paper} spacing={1} key={v.productVersionId} sx={{ p: 3 }}>
              <Chip color="primary" variant="outlined" sx={{ alignSelf: 'start' }} label={v.status} />
              <Typography variant="h2">
                From {formatDate(v.effectiveFrom)}
                {v.effectiveTo ? ' until ' + formatDate(v.effectiveTo) + ' (exclusive)' : ''}
              </Typography>
              <Typography>
                Entry age {v.minimumEntryAge}–{v.maximumEntryAge} · Term {v.minimumTermYears}–
                {v.maximumTermYears} years · Maximum expiry age {v.maximumExpiryAge}
              </Typography>
              <Typography>
                {[v.allowSingle && 'Single life', v.allowJointFirstDeath && 'Joint first death']
                  .filter(Boolean)
                  .join(' · ')}{' '}
                · {gbp.format(v.minimumCoverGbp)}–{gbp.format(v.maximumCoverGbp)}
              </Typography>
              {v.minimumCriticalIllnessGbp !== null && v.maximumCriticalIllnessGbp !== null && (
                <Typography>
                  Critical illness ·{' '}
                  {[v.allowAccelerated && 'Accelerated', v.allowAdditional && 'Additional']
                    .filter(Boolean)
                    .join(' · ')}{' '}
                  · {gbp.format(v.minimumCriticalIllnessGbp)}–{gbp.format(v.maximumCriticalIllnessGbp)}
                </Typography>
              )}
              <Typography>
                Cover bands {v.coverBands.join(', ')} · {v.ratePrecision} decimal places · Zero rates{' '}
                {v.allowZeroRates ? 'allowed' : 'blocked'}
              </Typography>
              <Typography color="text.secondary" variant="body2">
                {v.productVersionId} · {v.changedBy}
              </Typography>
            </Stack>
          ))}
        </>
      )}
    </Stack>
  )
}
