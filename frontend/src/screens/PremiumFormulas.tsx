import { FormulaLibrary } from './FormulaLibrary'
import { useState } from 'react'
import { Alert, Button, Paper, Stack, Typography } from '@mui/material'
import type { FormulaClient } from '../api/formulaClient'
import { useConfiguration } from '../state/useConfiguration'
import { gradients } from '../styles/theme'
import { formatDate } from '../utils/productForm'
import { FormulaSelect } from '../components/FormulaFields'
type Props = { client: FormulaClient }
export function PremiumFormulas({ client }: Props) {
  const { mount, retry, data, failure, reload } = useConfiguration(client.fetchProducts)
  const [selected, setSelected] = useState('')
  const product = data?.versions.find((v) => v.productVersionId === selected)
  return (
    <Stack ref={mount} key={retry} spacing={3} sx={{ mt: 3 }}>
      <Stack component={Paper} spacing={2} sx={{ background: gradients.welcome, color: 'white', p: 3 }}>
        <Typography variant="h2">Premium simulator</Typography>
        <Typography>
          Test formula and rate changes against synthetic scenarios. Comparisons do not change published
          premiums.
        </Typography>
      </Stack>
      {failure ? (
        <Alert severity="error" action={<Button onClick={reload}>Retry</Button>}>
          {failure}
        </Alert>
      ) : !data ? (
        <p role="status">Loading products…</p>
      ) : !data.versions.length ? (
        <Alert severity="info">Create a product version before setting up formulas.</Alert>
      ) : (
        <>
          <FormulaSelect
            label="Product version"
            value={selected}
            change={setSelected}
            options={data.versions.map((v) => [
              v.productVersionId,
              formatDate(v.effectiveFrom) + ' · ' + v.status + ' · ' + v.productVersionId,
            ])}
          />
          {product && (
            <FormulaLibrary
              key={selected}
              client={client}
              product={product}
              rates={data.rates.filter((r) => r.productVersionId === selected)}
            />
          )}
        </>
      )}
    </Stack>
  )
}
