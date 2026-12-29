import { useRef, useState, type FormEvent } from 'react'
import { Alert, Box, Button, InputAdornment, TextField, Typography } from '@mui/material'
import { ArrowRight, LockKeyhole, Mail } from 'lucide-react'
import { brand, Wordmark } from './theme'

export type SignIn = (email: string, password: string) => Promise<void>

export function Login({ signIn }: { signIn?: SignIn }) {
  const [errors, setErrors] = useState({ email: '', password: '', request: '' })
  const [pending, setPending] = useState(false)
  const busy = useRef(false)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy.current || !signIn) return
    const form = event.currentTarget
    const email = form.elements.namedItem('email') as HTMLInputElement
    const password = form.elements.namedItem('password') as HTMLInputElement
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
      setErrors(prev => ({ ...prev, request: 'Could not sign in. Check your details and try again.' }))
    } finally {
      busy.current = false
      setPending(false)
    }
  }

  return (
    <Box component="main" sx={{ minHeight: '100dvh', display: 'grid', gridTemplateColumns: { md: '44% 56%' }, gridTemplateRows: { xs: 'auto 1fr', md: '1fr' }, bgcolor: 'white' }}>
      <Box sx={{ position: 'relative', overflow: 'hidden', p: { xs: 3, md: 6 }, color: 'white', background: 'linear-gradient(155deg,' + brand.sidebar + ' 25%,#123779 84%,' + brand.primary + ')' }}>
        <Wordmark />
        <Typography component="p" sx={{ mt: '15vh', position: 'relative', zIndex: 1, fontSize: 'clamp(32px, 3.6vw, 60px)', fontWeight: 630, letterSpacing: '-.045em', lineHeight: 1.14, display: { xs: 'none', md: 'block' } }}>
          Life insurance.<br /><span style={{ color: '#95caff' }}>In one place.</span>
        </Typography>
        <Box component="svg" viewBox="0 0 450 330" preserveAspectRatio="none" aria-hidden="true" fill="none"
          sx={{ position: 'absolute', bottom: 0, right: 0, width: { xs: '36%', md: '100%' }, height: { xs: '100%', md: '58%' } }}>
          {Array.from({ length: 33 }, (_, i) => (
            <path key={i} d={`M-20 ${225+i*6} C140 ${60+i*9} 236 ${395-i*6} 480 ${70-i*4}`} stroke={i % 5 ? '#70b5ff' : '#99e7ff'} opacity={.25 + i * .017} />
          ))}
        </Box>
      </Box>
      <Box component="form" noValidate onSubmit={submit} aria-busy={pending}
        sx={{ alignSelf: 'center', width: '100%', maxWidth: 448, mx: 'auto', p: { xs: 3, sm: 5 } }}>
        <Typography variant="overline" color="primary" fontWeight={750} letterSpacing={1.5}>{brand.organisation}</Typography>
        <Typography variant="h1" tabIndex={-1} sx={{ mt: 1, mb: 1, fontSize: 32 }}>Welcome back</Typography>
        <Typography color="text.secondary" sx={{ mb: 3 }}>Sign in to your {brand.product} workspace.</Typography>
        <TextField fullWidth required type="email" name="email" label="Work email" autoComplete="username"
          disabled={!signIn || pending} error={!!errors.email} helperText={errors.email} sx={{ mb: 3 }}
          slotProps={{ input: { startAdornment: <InputAdornment position="start"><Mail size={18} /></InputAdornment> } }} />
        <TextField fullWidth required name="password" label="Password" type="password" autoComplete="current-password"
          disabled={!signIn || pending} error={!!errors.password} helperText={errors.password}
          slotProps={{ input: { startAdornment: <InputAdornment position="start"><LockKeyhole size={18} /></InputAdornment> } }} />
        <Button fullWidth type="submit" disabled={!signIn || pending} variant="contained" endIcon={<ArrowRight size={18} />} sx={{ my: 3 }}>
          {pending ? 'Signing in…' : 'Sign in'}
        </Button>
        {errors.request && <Alert severity="error">{errors.request}</Alert>}
        {!signIn && <Alert severity="info" role="status">Sign-in is unavailable in this preview.</Alert>}
      </Box>
    </Box>
  )
}
