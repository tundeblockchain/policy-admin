import { Box } from '@mui/material'
import { brand } from '../styles/theme'
export function Wordmark() {
  return (
    <Box
      component="span"
      sx={{
        display: 'inline-flex',
        alignItems: 'center',
        gap: '10px',
        fontWeight: 700,
        fontSize: 20,
        letterSpacing: '-.04em',
      }}
    >
      <svg width="33" height="35" viewBox="0 0 36 36" fill="currentColor" aria-hidden="true">
        <path d="M3 3h18a12 12 0 0 1 0 24h-5v-8h5a4 4 0 0 0 0-8H3zM3 14h9v16l-9 4z" />
        <path fill="#6ce0ff" d="M16 30h13l-5 4h-8z" />
      </svg>
      {brand.product}
    </Box>
  )
}
