import { Workspace } from './Workspace'
import type { AdminClient } from './adminClient'
import { focusHeading } from './focusHeading'
import { Box, Button, CssBaseline, ThemeProvider, Typography } from '@mui/material'
import { Navigate, Route, Routes } from 'react-router'
import { Login, type SignIn } from './Login'
import { theme } from './theme'
import type { Profile } from './profile'

export type Session =
  | { status: 'signedOut'; signIn?: SignIn }
  | { status: 'loading' }
  | { status: 'denied'; signOut: () => void }
  | { status: 'error'; retry: () => void; signOut?: () => void }
  | ({ status: 'ready'; signOut: () => void; admin?: AdminClient } & Profile)

export function App({ session }: { session: Session }) {
  const ready = session.status === 'ready'
  const content =
    session.status === 'loading' ? (
      <p role="status">Checking your access…</p>
    ) : session.status === 'error' ? (
      <Box component="main" sx={{ p: 4 }}>
        <p role="alert">Unable to load your account.</p>
        <Button onClick={session.retry}>Try again</Button>
        {session.signOut && <Button onClick={session.signOut}>Sign out</Button>}
      </Box>
    ) : session.status === 'denied' ? (
      <Routes>
        <Route
          path="/access-denied"
          element={
            <Box component="main" sx={{ p: 4 }}>
              <Typography variant="h1" ref={focusHeading} tabIndex={-1}>
                Access denied
              </Typography>
              <p>Contact your administrator to request access.</p>
              <Button onClick={session.signOut}>Sign out</Button>
            </Box>
          }
        />
        <Route path="*" element={<Navigate replace to="/access-denied" />} />
      </Routes>
    ) : (
      <Routes>
        {ready ? (
          ['/dashboard', '/account', '/admin/roles', '/admin/users'].map((path) => (
            <Route key={path} path={path} element={<Workspace session={session} />} />
          ))
        ) : (
          <Route path="/login" element={<Login signIn={session.signIn} />} />
        )}
        <Route path="*" element={<Navigate replace to={ready ? '/dashboard' : '/login'} />} />
      </Routes>
    )
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />
      {content}
    </ThemeProvider>
  )
}
