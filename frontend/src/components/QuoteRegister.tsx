import { Link } from 'react-router'
import { Button, Checkbox, Chip, Paper, Stack, TextField, Typography } from '@mui/material'
import { statuses, type Revision } from '../api/quoteHistory'
import { customerReferences, expiryTime, pounds } from '../state/savedQuotes'
import { gradients } from '../styles/theme'
import { focusHeading } from '../utils/focusHeading'
import { FormulaSelect } from './FormulaFields'

const minScenarios = 2
const maxScenarios = 4
export type Filters = { search: string; status: string; selected: string[] }
type Props = {
  rows: Revision[]
  filters: Filters
  update: (filters: Filters) => void
  compare: () => void
  busy: boolean
}

export function QuoteRegister({ rows, filters, update, compare, busy }: Props) {
  const { search, status, selected } = filters
  const results = rows.filter(
    (row) =>
      (status === 'All' || status === row.status) &&
      [row.quote.reference, row.input.kind, ...customerReferences(row.input)].some((text) =>
        text.toLowerCase().includes(search.trim().toLowerCase()),
      ),
  )
  return (
    <>
      <Stack component={Paper} spacing={1} sx={{ p: 3, background: gradients.welcome, color: 'white' }}>
        <Typography variant="h2" tabIndex={-1} ref={focusHeading}>
          Saved quotes
        </Typography>
        <Typography>Open a quote to review the terms or select up to {maxScenarios} to compare.</Typography>
      </Stack>
      <Stack component={Paper} spacing={2} sx={{ p: 2 }}>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
          <TextField
            fullWidth
            label="Search by quote, customer or type"
            value={search}
            onChange={(e) => update({ ...filters, search: e.target.value })}
          />
          <FormulaSelect
            label="Status"
            value={status}
            options={['All', ...statuses].map((value) => [value, value])}
            change={(status) => update({ ...filters, status })}
          />
        </Stack>
        <Stack direction="row" useFlexGap flexWrap="wrap" alignItems="center" spacing={1}>
          <Button variant="contained" disabled={busy || selected.length < minScenarios} onClick={compare}>
            Compare selected
          </Button>
          <Typography role="status">
            {selected.length} of {maxScenarios} selected
          </Typography>
          {!!selected.length && (
            <Button disabled={busy} onClick={() => update({ ...filters, selected: [] })}>
              Clear selection
            </Button>
          )}
        </Stack>
        {!results.length && (
          <Typography role="status">
            {rows.length ? 'No matching quotes.' : 'No saved quotes yet.'}
          </Typography>
        )}
        {results.map(({ quote, input, revision, status, expiresAt }) => {
          const ref = quote.reference
          const checked = selected.includes(ref)
          return (
            <Stack
              key={ref}
              direction="row"
              alignItems="center"
              spacing={1}
              sx={{ borderTop: 1, borderColor: 'divider', pt: 1 }}
            >
              <Checkbox
                checked={checked}
                disabled={busy || (!checked && selected.length >= maxScenarios)}
                slotProps={{ input: { 'aria-label': 'Compare ' + ref } }}
                onChange={() =>
                  update({
                    ...filters,
                    selected: checked ? selected.filter((id) => id !== ref) : [...selected, ref],
                  })
                }
              />
              <Stack flex={1} minWidth={0} sx={{ overflowWrap: 'anywhere' }}>
                <Stack direction="row" useFlexGap flexWrap="wrap" spacing={1} alignItems="center">
                  <Button component={Link} disabled={busy} to={'/quotes?quote=' + ref}>
                    {ref}
                  </Button>
                  <Chip
                    label={status}
                    color={status === 'Expired' ? 'warning' : 'primary'}
                    variant="outlined"
                    size="small"
                  />
                  <Typography fontWeight={700}>{pounds(quote.annualGbp)} annually</Typography>
                </Stack>
                <Typography variant="body2">
                  {input.kind} · Revision {revision} · {pounds(input.lifeCoverGbp)} life cover ·{' '}
                  {input.termYears} years
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Expiry · {expiryTime(new Date(expiresAt))} UK time
                </Typography>
              </Stack>
            </Stack>
          )
        })}
      </Stack>
    </>
  )
}
