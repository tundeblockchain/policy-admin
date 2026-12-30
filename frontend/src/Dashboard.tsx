import { Button, Paper, Stack, Typography } from '@mui/material'
import { ArrowRight, CircleCheck } from 'lucide-react'
import { Link } from 'react-router'
import type { Profile } from './profile'

function ViewAccount() {
  return (
    <Button variant="contained" component={Link} to="/account" endIcon={<ArrowRight size={16} />}>
      View account
    </Button>
  )
}

export function EmptyAccess() {
  return (
    <Paper sx={{ p: 3, mt: 3 }}>
      <Typography sx={{ mb: 2 }}>
        No permissions to view this dashboard. Contact your administrator to request access.
      </Typography>
      <ViewAccount />
    </Paper>
  )
}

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

function Capability({ label }: { label: string }) {
  return (
    <Stack component="li" direction="row" spacing={1} alignItems="center">
      <CircleCheck aria-hidden size={18} />
      <Typography color="text.primary">{label}</Typography>
    </Stack>
  )
}

export function Dashboard({ profile }: { profile: Profile }) {
  const internal = profile.brokerageId === null && profile.permissions.includes('internal.view')
  return (
    <Stack direction={{ xs: 'column', lg: 'row' }} spacing={3} sx={{ mt: 3 }}>
      <Stack
        component={Paper}
        spacing={2}
        sx={{
          p: { xs: 3, md: 4 },
          flex: 2,
          minWidth: 0,
          alignItems: 'start',
          bgcolor: 'primary.dark',
          color: 'white',
        }}
      >
        <Typography variant="overline">
          {profile.brokerageId ? 'Broker workspace' : internal ? 'Internal workspace' : 'Workspace'}
        </Typography>
        <Typography component="h2" variant="h5" fontWeight={700}>
          Welcome, {profile.displayName}
        </Typography>
        <Typography>Assigned roles: {profile.roles.join(', ') || 'None'}</Typography>
        {profile.brokerageId && (
          <Typography>
            Access limited to brokerage <strong>{profile.brokerageId}</strong>
          </Typography>
        )}
        <ViewAccount />
      </Stack>
      <Paper sx={{ p: 3, flex: 1, minWidth: 0 }}>
        <Typography component="h2" variant="h6">
          Your permissions
        </Typography>
        <Stack component="ul" spacing={2} sx={{ pl: 0, color: 'primary.main' }}>
          <Capability label="View dashboard" />
          {internal && <Capability label="View internal information" />}
        </Stack>
      </Paper>
    </Stack>
  )
}
