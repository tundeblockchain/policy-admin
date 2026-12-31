import { FormControl, FormLabel, FormControlLabel, RadioGroup, Radio, Stack, Typography } from '@mui/material'
import type { Customer } from '../api/customer'
import { mergeFields, type Field, type Source, type Choices, type Comparison } from '../api/customerMerge'

const date = new Intl.DateTimeFormat('en-GB', { timeZone: 'UTC', dateStyle: 'long' })
function value(customer: Customer, field: Field) {
  const [section, key] = field.split('.')
  if (section === 'addresses') {
    const rows = customer.addresses
      .filter((row) => row.use === key)
      .sort((a, b) => a.effectiveFrom.localeCompare(b.effectiveFrom))
    return rows.length
      ? rows.map(({ address, source, effectiveFrom, effectiveUntilExclusive }) => (
          <Typography component="span" display="block" key={effectiveFrom}>
            {[address.line1, address.line2, address.town, address.county, address.postcode, address.country]
              .filter(Boolean)
              .join(', ')}
            {' · '}
            {source} from {date.format(new Date(effectiveFrom))}
            {effectiveUntilExclusive &&
              ' until ' + date.format(new Date(effectiveUntilExclusive)) + ' (exclusive)'}
          </Typography>
        ))
      : 'Not recorded'
  }
  const group =
    section === 'personal'
      ? customer.details.personal
      : section === 'contact'
        ? customer.details.contact
        : customer.details.employment
  const data: unknown = Object.entries(group).find(([name]) => name === key)?.[1]
  if (typeof data === 'boolean') return data ? 'Yes' : 'No'
  if (typeof data !== 'string' || !data) return 'Not recorded'
  return field === 'personal.dateOfBirth' ? date.format(new Date(data)) : data
}
type Props = { comparison: Comparison; choices: Choices; select?: (field: Field, source: Source) => void }

export function MergeFields({ comparison, choices, select }: Props) {
  const { survivor, duplicate, fields } = comparison
  return (
    <Stack spacing={2}>
      {[survivor, duplicate].map((customer) => (
        <Stack key={customer.reference}>
          <Typography color="primary" fontWeight={600}>
            {customer === survivor ? 'Keep' : 'Archive'} {customer.reference}
          </Typography>
          <Typography>
            {customer.details.personal.givenNames} {customer.details.personal.surname} · Born{' '}
            {date.format(new Date(customer.details.personal.dateOfBirth))}
          </Typography>
        </Stack>
      ))}
      {!fields.length && <Typography>No conflicting fields.</Typography>}
      {fields.map((field) => {
        const chosen = choices[field]
        return (
          <Stack key={field} sx={{ borderTop: 1, borderColor: 'divider', pt: 2 }}>
            {select ? (
              <FormControl>
                <FormLabel id={field}>{mergeFields[field]}</FormLabel>
                <RadioGroup
                  aria-labelledby={field}
                  value={chosen ?? ''}
                  onChange={(_, v) => select(field, v === 'survivor' ? 'survivor' : 'duplicate')}
                >
                  <FormControlLabel
                    value="survivor"
                    control={<Radio />}
                    label={<span>Keep survivor · {value(survivor, field)}</span>}
                  />
                  <FormControlLabel
                    value="duplicate"
                    control={<Radio />}
                    label={<span>Use duplicate · {value(duplicate, field)}</span>}
                  />
                </RadioGroup>
              </FormControl>
            ) : (
              chosen && (
                <>
                  <Typography fontWeight={600}>{mergeFields[field]}</Typography>
                  <Typography component="div">
                    Selected from {comparison[chosen].reference} · {value(comparison[chosen], field)}
                  </Typography>
                  <Typography color="text.secondary" component="div">
                    Other value · {value(chosen === 'survivor' ? duplicate : survivor, field)}
                  </Typography>
                </>
              )
            )}
          </Stack>
        )
      })}
    </Stack>
  )
}
