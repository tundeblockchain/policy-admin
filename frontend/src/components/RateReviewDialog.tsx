import { useId, useState } from 'react'
import { useMediaQuery, useTheme } from '@mui/material'
import { Button, Dialog, DialogTitle, DialogActions, DialogContent, Stack, Typography } from '@mui/material'
import type { Publication } from '../api/publications'
import type { RateReviewClient } from '../api/rateReviewClient'
import { emptyFilters, type RateFilters } from '../api/rateReview'
import { RateReviewFilters } from './RateReviewFilters'
import { RateReviewPage } from './RateReviewPage'
type Props = { row: Publication; client: RateReviewClient; close: () => void }

export function RateReviewDialog({ row, client, close }: Props) {
  const title = useId()
  const mobile = useMediaQuery(useTheme().breakpoints.down('sm'))
  const [input, setInput] = useState(emptyFilters)
  const [filters, setFilters] = useState(emptyFilters)
  const [page, setPage] = useState(1)
  const [generation, setGeneration] = useState(0)
  function apply(next: RateFilters) {
    setFilters(next)
    setPage(1)
    setGeneration((value) => value + 1)
  }
  return (
    <Dialog open fullWidth maxWidth="lg" aria-labelledby={title} onClose={close} fullScreen={mobile}>
      <DialogTitle id={title}>Review rates</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2}>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Rate version {row.versionId}</Typography>
          <RateReviewFilters
            product={row.product}
            input={input}
            setInput={setInput}
            apply={() => apply(input)}
            clear={() => {
              setInput(emptyFilters)
              apply(emptyFilters)
            }}
          />
          <RateReviewPage
            key={generation + '-' + page}
            row={row}
            client={client}
            filters={filters}
            page={page}
            go={setPage}
            dirty={JSON.stringify(input) !== JSON.stringify(filters)}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={close}>Close</Button>
      </DialogActions>
    </Dialog>
  )
}
