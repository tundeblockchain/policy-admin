import { Box, Button, IconButton, Typography } from '@mui/material'
import { Menu } from 'lucide-react'
import { Link } from 'react-router'

type Props = { displayName: string; signOut: () => void; open: () => void }

export function WorkspaceHeader({ displayName, signOut, open }: Props) {
  return (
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
      <IconButton aria-label="Open navigation" onClick={() => open()} sx={{ display: { md: 'none' } }}>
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
        {displayName}
      </Typography>
      <Button onClick={signOut}>Sign out</Button>
    </Box>
  )
}
