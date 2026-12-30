import { useState } from 'react'
import { Box, Button, Drawer, IconButton, Typography } from '@mui/material'
import { LayoutDashboard, Menu, UserRound } from 'lucide-react'
import { Link, useMatch } from 'react-router'
import type { Session } from './App'
import { brand, Wordmark } from './theme'
import { focusHeading } from './focusHeading'
import { Account, Dashboard, EmptyAccess } from './Dashboard'

export function Workspace({ session }: { session: Extract<Session, { status: 'ready' }> }) {
  const [open, setOpen] = useState(false)
  const account = !!useMatch('/account')
  const dashboard = session.permissions.includes('dashboard.view')
  const links = [
    ['/dashboard', 'Dashboard', LayoutDashboard],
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
        const selected = account === (path === '/account')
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
          <Typography key={String(account)} variant="h1" ref={focusHeading} tabIndex={-1}>
            {account ? 'My account' : dashboard ? 'Dashboard' : 'Workspace access'}
          </Typography>
          {account ? (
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
