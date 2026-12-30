import { Button, Paper, Stack, Typography } from '@mui/material'
import { marketing, type Customer } from '../api/customer'
import { focusHeading } from '../utils/focusHeading'

const dates = new Intl.DateTimeFormat('en-GB', { dateStyle: 'long', timeZone: 'UTC' })
function date(value: string) {
  return dates.format(new Date(value))
}

export function CustomerOverview({ customer, change }: { customer: Customer; change?: () => void }) {
  const { reference, details, checks, addresses } = customer
  const { personal, employment, contact } = details
  return (
    <Stack spacing={2}>
      <Stack spacing={1} component={Paper} sx={{ p: 3 }}>
        <Typography color="primary" fontWeight={700}>
          {reference}
        </Typography>
        <Typography component="h2" variant="h5" ref={focusHeading} tabIndex={-1}>
          {personal.givenNames} {personal.surname}
        </Typography>
        <Typography>
          {personal.title} · Born {date(personal.dateOfBirth)} in {personal.countryOfBirth}
        </Typography>
        <Typography>
          Nationality: {personal.nationality} · Resident in {personal.countryOfResidence}
        </Typography>
        <Typography>
          {[employment.status, employment.occupation, employment.employer].filter(Boolean).join(' · ')}
        </Typography>
        <Typography>
          Identity: {checks.identityStatus} · Screening: {checks.screeningStatus}
        </Typography>
      </Stack>
      <Stack spacing={1} component={Paper} sx={{ p: 3 }}>
        <Typography variant="h2">Contact details</Typography>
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
      <Stack spacing={2} component={Paper} sx={{ p: 3, alignItems: 'start' }}>
        <Typography variant="h2">Address history</Typography>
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
    </Stack>
  )
}
