import { Box, Button, Stack, TextField, Typography } from '@mui/material'
import type { Version } from '../api/products'
import type { RateFilters } from '../api/rateReview'

type Props = {
  product: Version
  input: RateFilters
  setInput: (next: RateFilters) => void
  apply: () => void
  clear: () => void
}
export function RateReviewFilters({ product, input, setInput, apply, clear }: Props) {
  const benefits = ['Life']
  if (product.allowAccelerated) benefits.push('CriticalIllnessAccelerated')
  if (product.allowAdditional) benefits.push('CriticalIllnessAdditional')
  const field = (key: keyof RateFilters) => ({
    value: input[key],
    onChange: (e: React.ChangeEvent<HTMLInputElement>) => setInput({ ...input, [key]: e.target.value }),
  })
  const select = (key: keyof RateFilters, label: string, values: string[]) => (
    <TextField
      select
      label={label}
      {...field(key)}
      slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
    >
      <option value="">All</option>
      {values.map((value) => (
        <option key={value} value={value}>
          {key === 'smoker' ? (value === 'true' ? 'Yes' : 'No') : value}
        </option>
      ))}
    </TextField>
  )
  return (
    <Stack
      component="form"
      spacing={2}
      onSubmit={(e) => {
        e.preventDefault()
        apply()
      }}
    >
      <Typography variant="body2">
        Age and smoking status must match the same person on a joint rate.
      </Typography>
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: '1fr', sm: 'repeat(3,minmax(0,1fr))', md: 'repeat(5,minmax(0,1fr))' },
        }}
      >
        <TextField type="number" label="Age" slotProps={{ htmlInput: { min: 0 } }} {...field('age')} />
        {select('smoker', 'Smoker', ['true', 'false'])}
        <TextField
          type="number"
          label="Term (years)"
          slotProps={{ htmlInput: { min: 1 } }}
          {...field('termYears')}
        />
        {select('benefitCode', 'Benefit', benefits)}
        {select('coverBand', 'Cover band', product.coverBands)}
      </Box>
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained">
          Apply filters
        </Button>
        <Button onClick={clear}>Clear filters</Button>
      </Stack>
    </Stack>
  )
}
