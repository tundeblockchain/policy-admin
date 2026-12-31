import { Box, Button, Paper, Stack, Typography } from '@mui/material'
import { marketing, type Customer } from '../api/customer'

const dates = new Intl.DateTimeFormat('en-GB', { dateStyle: 'long', timeZone: 'UTC' })
export function date(value: string) {
  return dates.format(new Date(value))
}

export function CustomerOverview({ customer, change }: { customer: Customer; change?: () => void }) {
  const { details, addresses } = customer
  const { personal, employment, contact } = details
  return (
    <Box
      sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: 'repeat(2, minmax(0, 1fr))' }, gap: 2 }}
    >
      <Stack spacing={1} component={Paper} sx={{ p: 3 }}>
        <Typography variant="h2" component="h3">
          Personal details
        </Typography>
        <Typography>
          Title: {personal.title} · Country of birth: {personal.countryOfBirth}
        </Typography>
        <Typography>
          Nationality: {personal.nationality} · Resident in {personal.countryOfResidence}
        </Typography>
        <Typography>
          {[employment.status, employment.occupation, employment.employer].filter(Boolean).join(' · ')}
        </Typography>
      </Stack>
      <Stack spacing={1} component={Paper} sx={{ p: 3 }}>
        <Typography variant="h2" component="h3">
          Contact details
        </Typography>
        <Typography>
          {[contact.email, contact.mobile, contact.telephone].filter(Boolean).join(' · ') ||
            'No contact details recorded'}
        </Typography>
        <Typography>Preferred method: {contact.preferredMethod || 'Not recorded'}</Typography>
        <Typography>
          Marketing:{' '}
          {marketing
            .map(([key, label]) => {
              const value = contact[key]
              return label + ' ' + (value === true ? 'yes' : value === false ? 'no' : 'not recorded')
            })
            .join(' · ')}
        </Typography>
      </Stack>
      <Stack spacing={2} component={Paper} sx={{ p: 3, gridColumn: '1 / -1', alignItems: 'start' }}>
        <Typography variant="h2" component="h3">
          Address history
        </Typography>
        {!addresses.length && <Typography>No addresses recorded.</Typography>}
        {addresses.map(({ address, use, effectiveFrom, effectiveUntilExclusive }) => (
          <div key={use + effectiveFrom}>
            <Typography fontWeight={600}>
              {use} from {date(effectiveFrom)}
              {effectiveUntilExclusive ? ' until ' + date(effectiveUntilExclusive) + ' (exclusive)' : ''}
            </Typography>
            <Typography>
              {[address.line1, address.line2, address.town, address.county, address.postcode, address.country]
                .filter(Boolean)
                .join(', ')}
            </Typography>
          </div>
        ))}
        {change && (
          <Button variant="contained" onClick={change}>
            Change address
          </Button>
        )}
      </Stack>
    </Box>
  )
}
