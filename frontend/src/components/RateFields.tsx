import { Box, Stack, TextField, Typography } from '@mui/material'
import type { Version } from '../api/products'
import type { Upload } from '../api/rates'
import { formatDate } from '../utils/productForm'
type Input = Omit<Upload, 'file'> & { file?: File }
type Props = { versions: Version[]; input: Input; change: (value: Input) => void }
const header = 'Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate'
export function RateFields({ versions, input, change }: Props) {
  const selected = versions.find((v) => v.productVersionId === input.productVersionId)
  return (
    <>
      <TextField
        required
        fullWidth
        select
        label="Product version"
        value={input.productVersionId}
        slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
        onChange={(e) => {
          const product = versions.find((v) => v.productVersionId === e.target.value)
          change({
            ...input,
            productVersionId: e.target.value,
            effectiveFrom: product?.effectiveFrom ?? '',
            effectiveTo: product?.effectiveTo ?? '',
          })
        }}
      >
        <option value="">Select a version</option>
        {versions.map((v) => (
          <option key={v.productVersionId} value={v.productVersionId}>
            {formatDate(v.effectiveFrom)} · {v.status} · {v.productVersionId}
          </option>
        ))}
      </TextField>
      {selected && (
        <Typography>
          Cover bands {selected.coverBands.join(', ')} · {selected.ratePrecision} decimal places · Zero rates{' '}
          {selected.allowZeroRates ? 'allowed' : 'blocked'}
        </Typography>
      )}
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <TextField
          fullWidth
          required
          type="date"
          label="Effective from"
          slotProps={{ inputLabel: { shrink: true } }}
          value={input.effectiveFrom}
          onChange={(e) => change({ ...input, effectiveFrom: e.target.value })}
        />
        <TextField
          fullWidth
          type="date"
          label="End date (exclusive)"
          slotProps={{ inputLabel: { shrink: true } }}
          value={input.effectiveTo}
          onChange={(e) => change({ ...input, effectiveTo: e.target.value })}
        />
      </Stack>
      <TextField
        type="file"
        label="Rate file"
        onChange={(e) => {
          if (e.target instanceof HTMLInputElement) change({ ...input, file: e.target.files?.[0] })
        }}
        slotProps={{
          inputLabel: { shrink: true },
          htmlInput: {
            accept: '.csv,.xlsx',
          },
        }}
      />
      <Box component="details" sx={{ overflowWrap: 'anywhere' }}>
        <Box component="summary" sx={{ cursor: 'pointer', color: 'primary.main', fontWeight: 600 }}>
          CSV and Excel format
        </Box>
        <Typography sx={{ my: 1 }}>
          Use these columns in order. Include all eligible combinations for the selected product version.
        </Typography>
        <Box component="code" sx={{ display: 'block', p: 2, bgcolor: 'background.default' }}>
          {header}
        </Box>
        <Typography sx={{ mt: 1 }}>
          Use Single or Joint and true or false for smoking. Leave both second-life cells empty for Single.
          Include each joint pair once. Benefit codes are Life, CriticalIllnessAccelerated and
          CriticalIllnessAdditional.
        </Typography>
      </Box>
    </>
  )
}
