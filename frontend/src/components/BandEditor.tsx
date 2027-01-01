import { Stack, TextField, Typography } from '@mui/material'
import { validAmount } from '../api/approvals'
import { bandCodes, bandError, type ProductForm } from '../utils/productForm'

type Props = { values: ProductForm; change: (values: ProductForm) => void }
export function BandEditor({ values, change }: Props) {
  const codes = bandCodes(values.coverBands)
  const validCodes = codes.every(Boolean) && new Set(codes).size === codes.length
  const error = bandError(values)
  return (
    <Stack spacing={2}>
      <TextField
        required
        label="Cover band codes"
        value={values.coverBands}
        helperText="Separate codes with commas. Use the same spelling and case in rate files."
        error={!!values.coverBands && !validCodes}
        onChange={(event) => {
          const coverBands = event.target.value
          // Preserve a limit only when its code stays in the same position.
          const bandUpperLimitsGbp = bandCodes(coverBands)
            .slice(0, -1)
            .map((code, i) => (codes[i] === code ? (values.bandUpperLimitsGbp[i] ?? '') : ''))
          change({ ...values, coverBands, bandUpperLimitsGbp })
        }}
      />
      {validCodes && codes.length > 1 && (
        <>
          <Typography variant="body2">
            Set inclusive upper limits in ascending order. The final band ({codes.at(-1)}) covers higher
            amounts. Each benefit uses its own sum assured.
          </Typography>
          {codes.slice(0, -1).map((code, i) => {
            const value = values.bandUpperLimitsGbp[i]
            return (
              <TextField
                key={code}
                label={'Upper limit for ' + code + ' (£)'}
                required
                value={value}
                slotProps={{ htmlInput: { inputMode: 'decimal' } }}
                error={
                  !!value &&
                  (!validAmount(value) ||
                    (i > 0 && Number(value) <= Number(values.bandUpperLimitsGbp[i - 1])))
                }
                onChange={(event) =>
                  change({
                    ...values,
                    bandUpperLimitsGbp: values.bandUpperLimitsGbp.map((amount, index) =>
                      index === i ? event.target.value : amount,
                    ),
                  })
                }
              />
            )
          })}
        </>
      )}
      {values.coverBands && error && (
        <Typography role="status" color="error">
          {error}
        </Typography>
      )}
    </Stack>
  )
}
