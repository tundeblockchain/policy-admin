import { Button, Paper, Stack, Typography } from '@mui/material'
import { Link } from 'react-router'
import type { Profile } from '../api/profile'

export function Account({ profile, dashboard }: { profile: Profile; dashboard: boolean }) {
  return (
    <Stack component={Paper} spacing={2} sx={{ p: 3, mt: 3, alignItems: 'start' }}>
      <Typography fontWeight={700}>{profile.displayName}</Typography>
      <Typography>{profile.roles.join(', ') || 'No roles assigned'}</Typography>
      {profile.brokerageId && <Typography>Brokerage ID · {profile.brokerageId}</Typography>}
      {dashboard && (
        <Button component={Link} to="/dashboard">
          Back to dashboard
        </Button>
      )}
    </Stack>
  )
}
