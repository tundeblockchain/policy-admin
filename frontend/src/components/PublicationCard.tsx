import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { availableActions, commands, type Publication, type Command } from '../api/publications'
import { ProductDetails } from './ProductDetails'
import { useState } from 'react'
import type { RateReviewClient } from '../api/rateReviewClient'
import { RateReviewDialog } from './RateReviewDialog'
import { formatDate } from '../utils/productForm'
import { reference } from '../utils/questionnaireReferences'

type Props = { row: Publication; open: (action: Command) => void; rateReview?: RateReviewClient }
export function PublicationCard({ row, open, rateReview }: Props) {
  const [review, setReview] = useState(false)
  const { rate, product } = row
  return (
    <Stack component={Paper} spacing={1} sx={{ p: { xs: 2, md: 3 }, overflowWrap: 'anywhere' }}>
      <Chip
        sx={{ alignSelf: 'start' }}
        label={row.status}
        color={row.status === 'Published' ? 'success' : 'primary'}
        variant="outlined"
      />
      <Typography variant="h2">
        {row.kind} version · {formatDate(row.effectiveFrom)}
        {row.effectiveTo ? ' until ' + formatDate(row.effectiveTo) + ' (exclusive)' : ''}
      </Typography>
      <Typography>
        Submitted by {row.maker}
        {row.checker ? ' · Reviewed by ' + row.checker : ''}
      </Typography>
      {row.reason && <Typography>Reason · {row.reason}</Typography>}
      {rate && (
        <>
          <Typography fontWeight="bold">{rate.rowCount.toLocaleString('en-GB')} annual rates</Typography>
          <Typography>Rate version {reference('RAT', rate.rateVersionId)}</Typography>
          <Typography>Product status · {product.status}</Typography>
          {row.status === 'Pending' && product.status !== 'Published' && (
            <Typography>Publish the product version before approving its rates.</Typography>
          )}
        </>
      )}
      {row.status === 'Pending' &&
        row.canReject &&
        !row.canApprove &&
        (!rate || product.status === 'Published') && (
          <Typography>Check the effective dates against published versions before approving.</Typography>
        )}
      <ProductDetails version={product} />
      <Stack direction="row" flexWrap="wrap" useFlexGap spacing={1}>
        {rate && rateReview && (
          <>
            <Button variant="outlined" onClick={() => setReview(true)}>
              Review rates
            </Button>
            {review && <RateReviewDialog row={row} client={rateReview} close={() => setReview(false)} />}
          </>
        )}
        {availableActions(row).map((action) => (
          <Button
            key={action}
            variant={action === 'approve' ? 'contained' : 'outlined'}
            onClick={() => open(action)}
          >
            {commands[action]}
          </Button>
        ))}
      </Stack>
    </Stack>
  )
}
