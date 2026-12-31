import { useState } from 'react'
import { Alert, Button, Chip, Paper, Stack, Typography } from '@mui/material'
import type { ProductClient } from '../api/productClient'
import { ProductEditor } from '../components/ProductEditor'
import { useConfiguration } from '../state/useConfiguration'
import { gradients } from '../styles/theme'
import { formatDate } from '../utils/productForm'
import { focusHeading } from '../utils/focusHeading'
import type { PublicationClient } from '../api/publicationClient'
import { SubmitPublication } from '../components/SubmitPublication'
import { ProductDetails } from '../components/ProductDetails'
type Props = { client: ProductClient; publications?: PublicationClient }
export function ProductVersions({ client, publications }: Props) {
  const { mount, retry, data, setData, failure, setFailure, reload, busy, run } = useConfiguration(
    client.fetchCatalog,
  )
  const [editing, setEditing] = useState(false)
  const [saved, setSaved] = useState('')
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
                setSaved('Draft saved.')
                setEditing(false)
              },
            )
          }
        />
      ) : (
        <>
          {saved && (
            <Alert severity="success" role="status" ref={focusHeading} tabIndex={-1}>
              {saved}
            </Alert>
          )}
          <Button
            variant="contained"
            sx={{ alignSelf: 'start' }}
            onClick={() => {
              setEditing(true)
              setSaved('')
            }}
          >
            New version
          </Button>
          {!data.versions.length && <Typography>No product versions yet.</Typography>}
          {data.versions.map((v) => (
            <Stack
              component={Paper}
              spacing={1}
              key={v.productVersionId}
              sx={{ p: 3, overflowWrap: 'anywhere' }}
            >
              <Chip color="primary" variant="outlined" sx={{ alignSelf: 'start' }} label={v.status} />
              <Typography variant="h2">
                From {formatDate(v.effectiveFrom)}
                {v.effectiveTo ? ' until ' + formatDate(v.effectiveTo) + ' (exclusive)' : ''}
              </Typography>
              <ProductDetails version={v} />
              {publications && (
                <SubmitPublication
                  client={publications}
                  kind="Product"
                  versionId={v.productVersionId}
                  status={v.status}
                  onSubmitted={() => {
                    setData(
                      (current) =>
                        current && {
                          ...current,
                          versions: current.versions.map((row) =>
                            row.productVersionId === v.productVersionId ? { ...row, status: 'Pending' } : row,
                          ),
                        },
                    )
                    setSaved('Product submitted for approval.')
                  }}
                />
              )}
            </Stack>
          ))}
        </>
      )}
    </Stack>
  )
}
