import { Button, Paper, Stack, Typography } from '@mui/material'
import { Link } from 'react-router'
import type { Relationship } from '../api/customer'

// Context IDs are private. Keep repeated people and identical role sets distinct.
function identify(rows: Relationship[]) {
  const counts = new Map<string, number>()
  return rows.map((row) => {
    const identity = JSON.stringify([row.reference, row.roles])
    const occurrence = (counts.get(identity) ?? 0) + 1
    counts.set(identity, occurrence)
    return { ...row, key: identity + occurrence }
  })
}

export function CustomerRelationships({ rows }: { rows: Relationship[] }) {
  return (
    <Stack component={Paper} spacing={2} sx={{ p: 3 }}>
      <Typography variant="h2" component="h3">
        Relationships
      </Typography>
      {!rows.length && <Typography role="status">No relationships to show.</Typography>}
      {rows.length > 0 && (
        <Stack component="ul" spacing={2} sx={{ p: 0, listStyle: 'none' }}>
          {identify(rows).map(({ key, reference, displayName, roles }) => (
            <Stack
              component="li"
              key={key}
              spacing={1}
              direction={{ xs: 'column', md: 'row' }}
              alignItems={{ md: 'center' }}
              justifyContent="space-between"
            >
              <Button
                component={Link}
                to={'/customers/' + reference}
                sx={{ justifyContent: 'start', textAlign: 'left', pl: 0 }}
              >
                {displayName} · {reference}
              </Button>
              <Typography>{roles.join(' · ')}</Typography>
            </Stack>
          ))}
        </Stack>
      )}
    </Stack>
  )
}
