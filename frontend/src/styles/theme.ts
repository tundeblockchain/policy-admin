import { alpha, createTheme, darken } from '@mui/material/styles'

export const brand = {
  product: 'Policy Admin',
  organisation: 'Horizon Brokers',
  primary: '#2157D5',
  sidebar: '#0C1C38',
  accent: '#82D5FF',
}

const deepBlue = darken(brand.primary, 0.35)
const highlight = (opacity: number) => alpha(brand.accent, opacity)
export const gradients = {
  login: `radial-gradient(ellipse at 100% 100%, ${highlight(0.3)}, transparent 45%),
    linear-gradient(150deg, ${brand.sidebar} 20%, ${deepBlue} 75%, ${brand.primary})`,
  sidebar: `linear-gradient(165deg, ${alpha(brand.primary, 0.28)}, transparent 42%,
    ${alpha(brand.primary, 0.13)}) ${brand.sidebar}`,
  welcome: `radial-gradient(ellipse at 100% 0%, ${highlight(0.16)}, transparent 55%),
    linear-gradient(115deg, ${brand.sidebar}, ${deepBlue} 56%, ${brand.primary})`,
  panel: `linear-gradient(135deg, ${highlight(0.14)}, transparent 60%)`,
  action: `linear-gradient(110deg, ${brand.primary}, #175FE0)`,
}

export const navigation = {
  p: 2,
  color: 'white',
  background: gradients.sidebar,
  minHeight: '100%',
  width: 'min(240px, 100vw)',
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
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: {
        root: {
          minHeight: 44,
          '&.MuiButton-contained.MuiButton-colorPrimary:not(.Mui-disabled)': {
            backgroundImage: gradients.action,
            boxShadow: `0 4px 12px ${alpha(brand.primary, 0.18)}`,
            '&:hover': { backgroundImage: `linear-gradient(110deg, ${deepBlue}, ${brand.primary})` },
            '&[aria-current="page"]': { boxShadow: `inset 3px 0 ${brand.accent}` },
          },
        },
      },
    },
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
