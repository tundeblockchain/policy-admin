import { Checkbox, Chip, Stack, Typography } from '@mui/material'
import { ChevronRight } from 'lucide-react'
import { Link } from 'react-router'
import { QuoteStatus } from '../api/quoteCodes'
import type { Revision } from '../api/quoteHistory'
import { expiryTime, pounds } from '../state/savedQuotes'

type Props = {
  row: Revision
  checked: boolean
  busy: boolean
  limitReached: boolean
  toggle: () => void
}

export function QuoteCard({ row, checked, busy, limitReached, toggle }: Props) {
  const { quote, input, revision, status, expiresAt } = row
  const ref = quote.reference
  return (
    <Stack
      direction="row"
      alignItems="center"
      sx={{
        position: 'relative',
        isolation: 'isolate',
        border: 1,
        borderRadius: 2,
        borderColor: checked ? 'primary.main' : 'divider',
        bgcolor: checked ? 'action.selected' : 'background.paper',
        '&:hover, &:focus-within': { borderColor: 'primary.main', bgcolor: 'action.hover' },
      }}
    >
      {/* Keep the independent comparison control above the link's extended click area. */}
      <Checkbox
        sx={{ ml: 0.5, '&.Mui-disabled': { pointerEvents: 'auto', cursor: 'not-allowed' } }}
        checked={checked}
        disabled={busy || (!checked && limitReached)}
        slotProps={{ input: { 'aria-label': 'Compare ' + ref } }}
        onChange={toggle}
      />
      <Stack
        component={Link}
        to={'/quotes?quote=' + ref}
        aria-label={ref}
        aria-disabled={busy}
        onClick={(event) => {
          if (busy) event.preventDefault()
        }}
        tabIndex={busy ? -1 : 0}
        direction="row"
        alignItems="center"
        spacing={1}
        sx={{
          flex: 1,
          minWidth: 0,
          p: 1.5,
          pl: 0.5,
          color: 'inherit',
          textDecoration: 'none',
          pointerEvents: busy ? 'none' : 'auto',
          '&::after': { content: '""', position: 'absolute', inset: 0, zIndex: -1, borderRadius: 2 },
          '&:focus-visible::after': { outline: '2px solid', outlineColor: 'primary.main' },
        }}
      >
        <Stack flex={1} minWidth={0} spacing={0.5} sx={{ overflowWrap: 'anywhere' }}>
          <Stack direction="row" useFlexGap flexWrap="wrap" spacing={1} alignItems="center">
            <Typography fontWeight={700} color="primary.main">
              {ref}
            </Typography>
            <Chip
              label={QuoteStatus[status]}
              color={status === QuoteStatus.Expired ? 'warning' : 'primary'}
              variant="outlined"
              size="small"
            />
            <Typography fontWeight={700}>{pounds(quote.annualGbp)} annually</Typography>
          </Stack>
          <Typography variant="body2">
            {input.kind} · Revision {revision} · {pounds(input.lifeCoverGbp)} life cover · {input.termYears}{' '}
            years
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Expiry · {expiryTime(new Date(expiresAt))} UK time
          </Typography>
        </Stack>
        <ChevronRight aria-hidden="true" size={20} />
      </Stack>
    </Stack>
  )
}
