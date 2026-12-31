import { focusHeading } from '../utils/focusHeading'
import { useState } from 'react'
import {
  Alert,
  Box,
  Button,
  Checkbox,
  FormControlLabel,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import { limits, illness, options, type Draft, type Settings } from '../api/products'
import { initialForm, createDraft, validCoverAmounts } from '../utils/productForm'
type Props = {
  defaults: Settings
  busy: boolean
  failure?: string
  save: (draft: Draft) => void
  cancel: () => void
}
const grid = { display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2,minmax(0,1fr))' } }
const pennyGbp = '0.01'
export function ProductEditor({ defaults, busy, failure, save, cancel }: Props) {
  const [values, setValues] = useState(() => initialForm(defaults))
  const numeric = (key: keyof typeof limits | keyof typeof illness) => (
    <TextField
      required
      type="number"
      label={{ ...limits, ...illness }[key]}
      value={values[key]}
      onChange={(e) => setValues({ ...values, [key]: e.target.value })}
      slotProps={{ htmlInput: { step: key.endsWith('Gbp') ? pennyGbp : 1 } }}
    />
  )
  const option = (key: keyof typeof options) => (
    <FormControlLabel
      control={
        <Checkbox checked={values[key]} onChange={(e) => setValues({ ...values, [key]: e.target.checked })} />
      }
      label={options[key]}
    />
  )
  const date = (key: 'effectiveFrom' | 'effectiveTo', label: string) => (
    <TextField
      type="date"
      required={key === 'effectiveFrom'}
      label={label}
      slotProps={{ inputLabel: { shrink: true } }}
      value={values[key]}
      onChange={(e) => setValues({ ...values, [key]: e.target.value })}
    />
  )
  return (
    <Paper sx={{ p: { xs: 2, md: 3 } }}>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          if (validCoverAmounts(values)) save(createDraft(values))
        }}
      >
        <Stack component="fieldset" disabled={busy} sx={{ border: 0, p: 0, m: 0, minWidth: 0 }} spacing={3}>
          <Typography variant="h2" ref={focusHeading} tabIndex={-1}>
            New version
          </Typography>
          <Box sx={grid}>
            {date('effectiveFrom', 'Effective from')}
            {date('effectiveTo', 'End date (exclusive)')}
          </Box>
          <Typography variant="h2">Eligibility</Typography>
          <Box sx={grid}>
            {numeric('minimumEntryAge')}
            {numeric('maximumEntryAge')}
            {numeric('minimumTermYears')}
            {numeric('maximumTermYears')}
            {numeric('maximumExpiryAge')}
          </Box>
          <Typography variant="h2">Benefits</Typography>
          <Box sx={grid}>
            {option('allowSingle')}
            {option('allowJointFirstDeath')}
            {numeric('minimumCoverGbp')}
            {numeric('maximumCoverGbp')}
            {option('allowAccelerated')}
            {option('allowAdditional')}
            {(values.allowAccelerated || values.allowAdditional) && (
              <>
                {numeric('minimumCriticalIllnessGbp')}
                {numeric('maximumCriticalIllnessGbp')}
              </>
            )}
          </Box>
          <Typography variant="h2">Rate table rules</Typography>
          <Box sx={grid}>
            {numeric('ratePrecision')}
            {option('allowZeroRates')}
          </Box>
          <TextField
            required
            label="Cover band codes"
            helperText="Separate codes with commas. Use the same spelling and case in rate files."
            value={values.coverBands}
            onChange={(e) => setValues({ ...values, coverBands: e.target.value })}
          />
          {!validCoverAmounts(values) && (
            <Typography>Enter positive cover amounts that can be saved exactly to the penny.</Typography>
          )}
          {failure && <Alert severity="error">{failure}</Alert>}
          <Stack direction="row" spacing={2}>
            <Button variant="contained" type="submit" disabled={busy || !validCoverAmounts(values)}>
              {busy ? 'Saving…' : 'Save draft'}
            </Button>
            <Button onClick={cancel} disabled={busy}>
              Cancel
            </Button>
          </Stack>
        </Stack>
      </form>
    </Paper>
  )
}
