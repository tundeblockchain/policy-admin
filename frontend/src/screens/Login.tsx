import { LoginBrand } from '../components/LoginBrand'
import { focusHeading } from '../utils/focusHeading'
import { useRef, useState, type FormEvent } from 'react'
import { Alert, Box, Button, InputAdornment, TextField, Typography } from '@mui/material'
import { ArrowRight, LockKeyhole, Mail } from 'lucide-react'
import { brand } from '../styles/theme'

import type { SignIn } from '../state/session'

export function Login({ signIn }: { signIn?: SignIn }) {
  const [errors, setErrors] = useState({ email: '', password: '', request: '' })
  const [pending, setPending] = useState(false)
  const busy = useRef(false)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy.current || !signIn) return
    const form = event.currentTarget
    const email = form.elements.namedItem('email')
    const password = form.elements.namedItem('password')
    if (!(email instanceof HTMLInputElement) || !(password instanceof HTMLInputElement))
      throw new Error('Missing sign-in fields')
    setErrors({
      email: email.validity.valid ? '' : 'Enter a valid work email address.',
      password: password.value ? '' : 'Enter your password.',
      request: '',
    })
    if (!email.validity.valid) return email.focus()
    if (!password.value) return password.focus()
    busy.current = true
    setPending(true)
    try {
      await signIn(email.value.trim(), password.value)
    } catch {
      setErrors((prev) => ({ ...prev, request: 'Could not sign in. Check your details and try again.' }))
    } finally {
      busy.current = false
      setPending(false)
    }
  }

  return (
    <Box
      component="main"
      sx={{
        minHeight: '100dvh',
        display: 'grid',
        gridTemplateColumns: { md: '44% 56%' },
        gridTemplateRows: { xs: 'auto 1fr', md: '1fr' },
        bgcolor: 'white',
      }}
    >
      <LoginBrand />
      <Box
        component="form"
        noValidate
        onSubmit={(event) => void submit(event)}
        aria-busy={pending}
        sx={{ alignSelf: 'center', width: '100%', maxWidth: 448, mx: 'auto', p: { xs: 3, sm: 5 } }}
      >
        <Typography variant="overline" color="primary" fontWeight={750} letterSpacing={1.5}>
          {brand.organisation}
        </Typography>
        <Typography ref={focusHeading} variant="h1" tabIndex={-1} sx={{ mt: 1, mb: 1, fontSize: 32 }}>
          Welcome back
        </Typography>
        <Typography color="text.secondary" sx={{ mb: 3 }}>
          Sign in to your {brand.product} workspace.
        </Typography>
        <TextField
          fullWidth
          required
          type="email"
          name="email"
          label="Work email"
          autoComplete="username"
          disabled={!signIn || pending}
          error={!!errors.email}
          helperText={errors.email}
          sx={{ mb: 3 }}
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <Mail size={18} />
                </InputAdornment>
              ),
            },
          }}
        />
        <TextField
          fullWidth
          required
          name="password"
          label="Password"
          type="password"
          autoComplete="current-password"
          disabled={!signIn || pending}
          error={!!errors.password}
          helperText={errors.password}
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <LockKeyhole size={18} />
                </InputAdornment>
              ),
            },
          }}
        />
        <Button
          fullWidth
          type="submit"
          disabled={!signIn || pending}
          variant="contained"
          endIcon={<ArrowRight size={18} />}
          sx={{ my: 3 }}
        >
          {pending ? 'Signing in…' : 'Sign in'}
        </Button>
        {errors.request && <Alert severity="error">{errors.request}</Alert>}
        {!signIn && (
          <Alert severity="info" role="status">
            Sign-in is unavailable in this preview.
          </Alert>
        )}
      </Box>
    </Box>
  )
}
