import { useState } from 'react'
import { Box, Button, Drawer, IconButton, Typography } from '@mui/material'
import { LayoutDashboard, Menu, UserRound, Users, Shield } from 'lucide-react'
import { Administration } from '../screens/Administration'
import { Link, useMatch } from 'react-router'
import type { Session } from '../state/session'
import { Wordmark } from '../components/Wordmark'
import { brand } from '../styles/theme'
import { focusHeading } from '../utils/focusHeading'
import { Account } from '../screens/Account'
import { Dashboard, EmptyAccess } from '../screens/Dashboard'

export function Workspace({ session }: { session: Extract<Session, { status: 'ready' }> }) {
  const [open, setOpen] = useState(false)
  const account = !!useMatch('/account')
  const dashboard = session.permissions.includes('dashboard.view')
  const internal = session.brokerageId === null && !!session.admin
  const users = internal && session.permissions.includes('users.fetch')
  const roles = internal && session.permissions.includes('roles.fetch')
  const area = useMatch('/admin/:area')?.params.area?.toLowerCase()
  const allowed = area === 'users' ? users : roles
  const title = area
    ? allowed
      ? area === 'users'
        ? 'Users'
        : 'Roles'
      : 'Access denied'
    : account
      ? 'My account'
      : dashboard
        ? 'Dashboard'
        : 'Workspace access'
  const links = [
    ['/dashboard', 'Dashboard', LayoutDashboard],
    ['/admin/users', 'Users', Users],
    ['/admin/roles', 'Roles', Shield],
    ['/account', 'My account', UserRound],
  ] as const
  const nav = (
    <Box
      component="nav"
      aria-label="Workspace"
      sx={{ p: 2, color: 'white', bgcolor: brand.sidebar, minHeight: '100%', width: 'min(240px, 100vw)' }}
    >
      <Box sx={{ px: 1, mb: 4 }}>
        <Wordmark />
      </Box>
      {links.map(([path, text, Icon]) => {
        if (path === '/dashboard' && !dashboard) return null
        if ((path === '/admin/users' && !users) || (path === '/admin/roles' && !roles)) return null
        const selected = title === text
        return (
          <Button
            key={path}
            component={Link}
            to={path}
            fullWidth
            startIcon={<Icon size={18} />}
            onClick={() => setOpen(false)}
            aria-current={selected ? 'page' : undefined}
            variant={selected ? 'contained' : 'text'}
            sx={{ color: 'white', justifyContent: 'start', pl: 'clamp(8px, 100vw - 212px, 24px)', mb: 1 }}
          >
            {text}
          </Button>
        )
      })}
    </Box>
  )
  return (
    <Box sx={{ display: 'flex', minHeight: '100dvh' }}>
      <Box
        component="a"
        href="#content"
        sx={{ position: 'absolute', top: -60, ':focus': { top: 0, bgcolor: 'white', p: 1 } }}
      >
        Skip to content
      </Box>
      <Box sx={{ display: { xs: 'none', md: 'block' } }}>{nav}</Box>
      <Drawer open={open} onClose={() => setOpen(false)}>
        {nav}
      </Drawer>
      <Box sx={{ flex: 1, minWidth: 0 }}>
        <Box
          component="header"
          sx={{
            bgcolor: 'white',
            display: 'flex',
            flexWrap: 'wrap',
            alignItems: 'center',
            p: 1.5,
            gap: 1,
            borderBottom: 1,
            borderColor: 'divider',
          }}
        >
          <IconButton
            aria-label="Open navigation"
            onClick={() => setOpen(true)}
            sx={{ display: { md: 'none' } }}
          >
            <Menu />
          </IconButton>
          <Typography
            component={Link}
            to="/account"
            sx={{
              flex: 1,
              minWidth: 96,
              minHeight: 44,
              display: 'flex',
              alignItems: 'center',
              color: 'inherit',
              textDecoration: 'none',
            }}
          >
            {session.displayName}
          </Typography>
          <Button onClick={session.signOut}>Sign out</Button>
        </Box>
        <Box component="main" id="content" tabIndex={-1} sx={{ p: { xs: 2, md: 4 } }}>
          <Typography key={title} variant="h1" ref={focusHeading} tabIndex={-1}>
            {title}
          </Typography>
          {area ? (
            allowed && session.admin ? (
              <Administration
                key={area}
                area={area === 'users' ? 'users' : 'roles'}
                client={session.admin}
                editable={roles && session.permissions.includes(area + '.edit')}
              />
            ) : (
              <p>Contact your administrator to request access.</p>
            )
          ) : account ? (
            <Account profile={session} dashboard={dashboard} />
          ) : dashboard ? (
            <Dashboard profile={session} />
          ) : (
            <EmptyAccess />
          )}
        </Box>
      </Box>
    </Box>
  )
}
