import { useId, useState } from 'react'
import {
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import type { CustomerClient } from '../api/customerClient'
import type { LifeFields } from '../state/quoteForm'
import { RelationshipSearch } from './RelationshipSearch'
import { FormulaSelect } from './FormulaFields'
type Props = {
  label: 'First' | 'Second'
  customers?: CustomerClient
  exclude?: string
  value: LifeFields
  change: (value: LifeFields) => void
}
export function QuoteLife({ label, customers, exclude, value, change }: Props) {
  const [search, setSearch] = useState(false)
  const title = useId()
  const caption = label.toLowerCase() + ' customer'
  return (
    <Stack
      component="fieldset"
      spacing={2}
      sx={{ m: 0, border: 0, p: 2, bgcolor: 'background.default', borderRadius: 1, minWidth: 0 }}
    >
      <Typography component="legend" variant="subtitle1" fontWeight={700}>
        {label} life
      </Typography>
      {customers ? (
        <>
          {value.customer && (
            <Typography sx={{ overflowWrap: 'anywhere' }}>
              {value.customer.displayName} · {value.customer.relatedReference}
            </Typography>
          )}
          <Button variant="outlined" onClick={() => setSearch(true)}>
            {value.customer ? 'Change ' : 'Select '}
            {caption}
          </Button>
          {search && (
            <Dialog fullWidth open aria-labelledby={title} onClose={() => setSearch(false)}>
              <DialogTitle id={title}>Select {caption}</DialogTitle>
              <DialogContent sx={{ pt: 2 }}>
                <Stack sx={{ pt: 1 }}>
                  <RelationshipSearch
                    client={customers}
                    reference={exclude ?? ''}
                    select={(customer) => {
                      // Smoking belongs to the chosen life. Never transfer it to a different customer.
                      const replaced =
                        value.customer && value.customer.relatedReference !== customer.relatedReference
                      change({ ...value, customer, smoking: replaced ? '' : value.smoking })
                      setSearch(false)
                    }}
                  />
                </Stack>
              </DialogContent>
              <DialogActions>
                <Button onClick={() => setSearch(false)}>Cancel</Button>
              </DialogActions>
            </Dialog>
          )}
        </>
      ) : (
        <TextField
          required
          type="date"
          label={label + ' date of birth'}
          value={value.birth}
          slotProps={{ inputLabel: { shrink: true } }}
          onChange={(event) => change({ ...value, birth: event.target.value })}
        />
      )}
      <FormulaSelect
        label={label + ' smoking status'}
        value={value.smoking}
        change={(smoking) => change({ ...value, smoking })}
        options={[
          ['yes', 'Smoker'],
          ['no', 'Non-smoker'],
        ]}
      />
    </Stack>
  )
}
