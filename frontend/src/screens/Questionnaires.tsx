import { useState } from 'react'
import { Alert, Button, Stack, Paper, Typography } from '@mui/material'
import type { QuestionnaireClient } from '../api/questionnaireClient'
import { useConfiguration } from '../state/useConfiguration'
import { QuestionSelect } from '../components/QuestionSelect'
import { gradients } from '../styles/theme'
import { formatDate } from '../utils/productForm'
import { QuestionnaireWorkspace } from './QuestionnaireWorkspace'

export function Questionnaires({ client }: { client: QuestionnaireClient }) {
  const { mount, retry, data, failure, reload } = useConfiguration(client.fetchProducts)
  const [product, select] = useState('')
  return (
    <Stack spacing={3} ref={mount} key={retry} sx={{ mt: 3, overflowWrap: 'anywhere' }}>
      <Stack component={Paper} spacing={1} sx={{ background: gradients.welcome, color: 'white', p: 3 }}>
        <Typography variant="h2">Questionnaires and underwriting rules</Typography>
        <Typography>
          Configure disclosures and test decisions with fictional answers only. Saved versions stay outside
          live cases.
        </Typography>
      </Stack>
      {failure ? (
        <Alert severity="error" action={<Button onClick={reload}>Retry</Button>}>
          {failure}
        </Alert>
      ) : !data ? (
        <p role="status">Loading products…</p>
      ) : !data.versions.length ? (
        <Alert severity="info">Create a product version first.</Alert>
      ) : (
        <QuestionSelect
          label="Product version"
          options={data.versions.map((v) => ({
            value: v.productVersionId,
            label: formatDate(v.effectiveFrom) + ' · ' + v.status + ' · ' + v.productVersionId,
          }))}
          value={product}
          change={select}
        />
      )}
      {product && <QuestionnaireWorkspace key={product} product={product} client={client} />}
    </Stack>
  )
}
