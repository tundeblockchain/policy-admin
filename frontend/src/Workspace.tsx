import { useState } from 'react'
import { Box, Button, Drawer, IconButton, Paper, Typography } from '@mui/material'
import { LayoutDashboard, Menu, UserRound } from 'lucide-react'
import { Link, useMatch } from 'react-router'
import type { Session } from './App'
import { brand, Wordmark } from './theme'
import { focusHeading } from './focusHeading'
export function Workspace({ session }: { session: Extract<Session, { status: 'ready' }> }) {
  const [open, setOpen] = useState(false)
  const account = !!useMatch('/account')
  const links = [
    ['/dashboard', 'Dashboard', LayoutDashboard],
    ['/account', 'My account', UserRound],
  ] as const
  const nav = (
    <Box
      component="nav"
      aria-label="Workspace"
      sx={{ p: 2, color: 'white', bgcolor: brand.sidebar, height: '100%', width: 240 }}
    >
      <Box sx={{ px: 1, mb: 4 }}>
        <Wordmark />
      </Box>
      {links.map(([path, text, Icon]) => {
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
            sx={{ color: 'white', justifyContent: 'start', pl: 3, mb: 1 }}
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
            sx={{ flex: 1, minWidth: 0, color: 'inherit', textDecoration: 'none' }}
          >
            {session.displayName}
          </Typography>
          <Button onClick={session.signOut}>Sign out</Button>
        </Box>
        <Box component="main" id="content" tabIndex={-1} sx={{ p: { xs: 2, md: 4 } }}>
          <Typography key={String(account)} variant="h1" ref={focusHeading} tabIndex={-1}>
            {account ? 'My account' : 'Dashboard'}
          </Typography>
          <Box
            sx={{ display: 'grid', gridTemplateColumns: { md: 'repeat(2, minmax(0, 1fr))' }, gap: 2, my: 3 }}
          >
            <Paper variant="outlined" sx={{ p: 3 }}>
              <Typography variant="h2" gutterBottom>
                {session.displayName}
              </Typography>
              <Typography>{session.roles.join(', ') || 'No assigned roles'}</Typography>
              <Typography color="text.secondary">{session.brokerageId ?? 'No brokerage assigned'}</Typography>
            </Paper>
            <Paper variant="outlined" sx={{ p: 3 }}>
              <Typography variant="h2">Your permissions</Typography>
              {session.permissions.length ? (
                <ul>
                  {session.permissions.map((p) => (
                    <li key={p}>{p}</li>
                  ))}
                </ul>
              ) : (
                <p>No permissions assigned. Contact your administrator.</p>
              )}
            </Paper>
          </Box>
          <Button component={Link} to={account ? '/dashboard' : '/account'} variant="contained">
            {account ? 'Back to dashboard' : 'View account'}
          </Button>
        </Box>
      </Box>
    </Box>
  )
}
