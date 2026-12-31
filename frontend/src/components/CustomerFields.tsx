import { PersonalSelect } from './PersonalSelect'
import { Box, TextField, Typography } from '@mui/material'
import { marketing } from '../api/customer'

const grid = { display: 'grid', gap: 2, gridTemplateColumns: { sm: 'repeat(2, minmax(0,1fr))' } }
type FieldProps = { name: string; label: string; optional?: boolean; type?: string }
function Field({ name, label, optional = false, type = 'text' }: FieldProps) {
  return (
    <TextField
      name={name}
      label={label}
      type={type}
      required={!optional}
      slotProps={{
        inputLabel: type === 'date' ? { shrink: true } : undefined,
        htmlInput: { pattern: !optional && type === 'text' ? '.*\\S.*' : undefined },
      }}
    />
  )
}
export function PersonalFields() {
  return (
    <>
      <Typography variant="h2">Personal details</Typography>
      <Box sx={grid}>
        <PersonalSelect name="title" label="Title" />
        <Field name="givenNames" label="Given names" />
        <Field name="surname" label="Surname" />
        <Field name="dateOfBirth" label="Date of birth" type="date" />
        <Field name="nationality" label="Nationality" />
        <PersonalSelect name="countryOfBirth" label="Country of birth" />
        <PersonalSelect name="countryOfResidence" label="Country of residence" />
      </Box>
      <Typography variant="h2">Employment</Typography>
      <Box sx={grid}>
        <Field name="status" label="Employment status" />
        <Field name="occupation" label="Occupation" optional />
        <Field name="employer" label="Employer" optional />
      </Box>
      <Typography variant="h2">Contact details</Typography>
      <Box sx={grid}>
        <Field name="email" label="Email address" type="email" optional />
        <Field name="mobile" label="Mobile" type="tel" optional />
        <Field name="telephone" label="Telephone" type="tel" optional />
        <Field name="preferredMethod" label="Preferred contact method" optional />
      </Box>
      <Typography variant="h2">Marketing preferences</Typography>
      <Box sx={grid}>
        {marketing.map(([name, label]) => (
          <TextField
            key={name}
            name={name}
            select
            defaultValue=""
            label={label + ' marketing'}
            slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
          >
            <option value="">Not recorded</option>
            <option value="yes">Yes</option>
            <option value="no">No</option>
          </TextField>
        ))}
      </Box>
    </>
  )
}
export function AddressFields() {
  return (
    <>
      <Typography variant="h2">Residential address</Typography>
      <Box sx={grid}>
        <Field name="line1" label="Address line 1" />
        <Field name="line2" label="Address line 2" optional />
        <Field name="town" label="Town or city" />
        <Field name="county" label="County" optional />
        <Field name="postcode" label="Postcode" />
        <Field name="country" label="Country" />
        <Field name="effectiveFrom" label="Effective from" type="date" />
      </Box>
    </>
  )
}
