import { Box } from '@mui/material'
import { createTheme } from '@mui/material/styles'

export const brand = {
  product: 'Policy Admin',
  organisation: 'Horizon Brokers',
  primary: '#2157D5',
  sidebar: '#0C1C38',
}

export const theme = createTheme({
  palette: {
    primary: { main: brand.primary },
    background: { default: '#F4F7FC' },
    text: { primary: '#142849', secondary: '#536781' },
    divider: '#DFE6F0',
  },
  shape: { borderRadius: 10 },
  typography: {
    fontFamily: '"Inter Variable", system-ui, sans-serif',
    h1: { fontSize: 24, fontWeight: 680, letterSpacing: '-0.035em' },
    h2: { fontSize: 17, fontWeight: 650 },
    button: { textTransform: 'none', fontWeight: 600 },
  },
  components: {
    MuiButton: { defaultProps: { disableElevation: true }, styleOverrides: { root: { minHeight: 44 } } },
    MuiIconButton: { styleOverrides: { root: { minWidth: 44, minHeight: 44 } } },
    MuiCssBaseline: {
      styleOverrides: {
        body: { overflowWrap: 'anywhere' },
        'a:focus-visible, button:focus-visible, .MuiButtonBase-root.Mui-focusVisible': {
          outline: '3px solid #77A8FF',
          outlineOffset: 1,
        },
        'h1:focus': { outline: 'none' },
      },
    },
  },
})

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
