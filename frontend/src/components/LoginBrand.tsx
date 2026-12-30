import { Box, Typography } from '@mui/material'
import { Wordmark } from './Wordmark'
import { brand } from '../styles/theme'
export function LoginBrand() {
  return (
    <Box
      sx={{
        position: 'relative',
        overflow: 'hidden',
        p: { xs: 3, md: 6 },
        color: 'white',
        background: 'linear-gradient(155deg,' + brand.sidebar + ' 25%,#123779 84%,' + brand.primary + ')',
      }}
    >
      <Wordmark />
      <Typography
        component="p"
        sx={{
          mt: '15vh',
          position: 'relative',
          zIndex: 1,
          fontSize: 'clamp(32px, 3.6vw, 60px)',
          fontWeight: 630,
          letterSpacing: '-.045em',
          lineHeight: 1.14,
          display: { xs: 'none', md: 'block' },
        }}
      >
        Life insurance.
        <br />
        <Box component="span" sx={{ color: '#95caff' }}>
          In one place.
        </Box>
      </Typography>
      <Box
        component="svg"
        viewBox="0 0 450 330"
        preserveAspectRatio="none"
        aria-hidden="true"
        fill="none"
        sx={{
          position: 'absolute',
          bottom: 0,
          right: 0,
          width: { xs: '36%', md: '100%' },
          height: { xs: '100%', md: '58%' },
        }}
      >
        {Array.from({ length: 33 }, (_, i) => (
          <path
            key={i}
            d={`M-20 ${225 + i * 6} C140 ${60 + i * 9} 236 ${395 - i * 6} 480 ${70 - i * 4}`}
            stroke={i % 5 ? '#70b5ff' : '#99e7ff'}
            opacity={0.25 + i * 0.017}
          />
        ))}
      </Box>
    </Box>
  )
}
