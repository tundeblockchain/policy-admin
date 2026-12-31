import { useState } from 'react'
import { Stack, TextField } from '@mui/material'

const titles = ['Mr', 'Mrs', 'Miss', 'Ms', 'Mx', 'Dr', 'Professor', 'Rev', 'Sir', 'Dame', 'Lord', 'Lady']
const regions = new Intl.DisplayNames('en-GB', { type: 'region' })
// ISO 3166-1 alpha-2 codes. Keep the UK first without preselecting it.
const codes = `AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ
BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ
CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ
DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR
GA GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY
HK HM HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM JO JP
KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY
MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ
NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT PW PY
QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ
TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ
VA VC VE VG VI VN VU WF WS YE YT ZA ZM ZW`
const countries = [
  'United Kingdom',
  ...codes
    .split(/\s+/)
    .map((code) => regions.of(code) ?? code)
    .sort((a, b) => a.localeCompare(b, 'en-GB')),
]
const other = 'Other'
type Props = { name: 'title' | 'countryOfBirth' | 'countryOfResidence'; label: string }

export function PersonalSelect({ name, label }: Props) {
  const [custom, setCustom] = useState(false)
  const options = name === 'title' ? titles : countries
  return (
    <Stack spacing={2} sx={{ minWidth: 0 }}>
      <TextField
        id={name}
        name={custom ? undefined : name}
        select
        required
        defaultValue=""
        label={label}
        onChange={(event) => setCustom(event.target.value === other)}
        slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
      >
        <option value="">Select {label.toLowerCase()}</option>
        {options.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
        <option value={other}>Other</option>
      </TextField>
      {custom && (
        <TextField
          name={name}
          label={'Specify ' + label.toLowerCase()}
          required
          slotProps={{ htmlInput: { pattern: '.*\\S.*' } }}
        />
      )}
    </Stack>
  )
}
