import { Box, Chip, Stack, Typography } from '@mui/material'
import type { Simulation } from '../api/questionnaires'
import { reference } from '../utils/questionnaireReferences'
export function SimulationHistory({ items }: { items: Simulation[] }) {
  return (
    <Stack spacing={2}>
      <Typography variant="h2">Simulation history</Typography>
      {!items.length && <Typography>No simulations for this rule version.</Typography>}
      {items.map((item) => (
        <Box key={item.simulationId} component="details">
          <Box component="summary" sx={{ cursor: 'pointer' }}>
            <Chip
              label={item.outcome}
              color={item.outcome === 'Accept' ? 'success' : item.outcome === 'Refer' ? 'warning' : 'error'}
            />{' '}
            {item.scenario} · {new Date(item.dateModified).toLocaleString('en-GB')}
          </Box>
          <Typography>Matched rules · {item.matchedRuleCodes.join(', ') || 'None'}</Typography>
          <Typography>
            Saved by {item.changedBy} · {reference('SIM', item.simulationId)}
          </Typography>
          {item.answers.map((a) => (
            <Typography key={JSON.stringify([a.fieldCode, a.occurrence])}>
              {a.fieldCode} {a.occurrence || ''} · {a.values.join(', ')}
            </Typography>
          ))}
        </Box>
      ))}
    </Stack>
  )
}
