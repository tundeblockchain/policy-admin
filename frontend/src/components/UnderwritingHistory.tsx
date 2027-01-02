import { Stack, Typography } from '@mui/material'
import type { WorkHistory } from '../api/underwriting'
import { actions, benefits, units, outcomes } from '../state/underwritingLabels'
import { expiryTime } from '../state/savedQuotes'
import { Terms } from './TermEditor'

export function ActionDetails({ item }: { item: WorkHistory }) {
  return (
    <Stack spacing={0.5}>
      <Typography fontWeight={700}>
        {actions[item.kind]}
        {item.life ? ' · Life ' + item.life : ''}
        {item.outcome ? ' · ' + outcomes[item.outcome] : ''}
      </Typography>
      {item.reason && <Typography>{item.reason}</Typography>}
      {item.assignee && <Typography>Assigned to {item.assignee}</Typography>}
      <Terms items={item.terms} />
      {item.loadings.map((entry, i) => (
        <Typography key={i}>
          {benefits[entry.benefit]} · {units[entry.kind]} · {entry.amount}
        </Typography>
      ))}
      <Typography variant="body2" color="text.secondary">
        {item.changedBy} · {expiryTime(new Date(item.dateModified))} UK time
      </Typography>
    </Stack>
  )
}
export function UnderwritingHistory({ items }: { items: WorkHistory[] }) {
  if (!items.length) return null
  return (
    <Stack spacing={2}>
      <Typography variant="h3">Case history</Typography>
      {[...items]
        .sort((a, b) => b.revision - a.revision)
        .map((item) => (
          <ActionDetails key={item.revision} item={item} />
        ))}
    </Stack>
  )
}
