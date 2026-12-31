import { useCallback } from 'react'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { useConfiguration } from '../state/useConfiguration'
import type { Publication } from '../api/publications'
import type { RateReviewClient } from '../api/rateReviewClient'
import type { RateFilters } from '../api/rateReview'
import { downloadRates } from '../utils/downloadRates'
import { RateComparisonTable } from './RateComparisonTable'
type Props = {
  row: Publication
  client: RateReviewClient
  filters: RateFilters
  page: number
  go: (page: number) => void
  dirty: boolean
}

export function RateReviewPage({ row, client, filters, page, go, dirty }: Props) {
  const load = useCallback(
    (signal: AbortSignal) => client.fetchPage(row.id, row.versionId, filters, page, signal),
    [client, row, filters, page],
  )
  const { mount, retry, data, failure, reload, busy, run } = useConfiguration(load)
  return (
    <Stack key={retry} ref={mount} spacing={2}>
      {failure && (
        <Alert
          severity="error"
          action={<Button onClick={reload}>{data ? 'Refresh comparison' : 'Retry'}</Button>}
        >
          {failure}
        </Alert>
      )}
      {!data && !failure && <Typography role="status">Loading rates…</Typography>}
      {data && (
        <>
          <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>
            {data.previousRateVersionId
              ? 'Compared with the latest earlier published rates for this product version · ' +
                data.previousRateVersionId
              : 'No earlier published rates for this product version.'}
          </Typography>
          {dirty && <Alert severity="info">Apply your filters to update the results and download.</Alert>}
          <Stack
            direction={{ xs: 'column', sm: 'row' }}
            alignItems={{ sm: 'center' }}
            justifyContent="space-between"
            spacing={1}
          >
            <Typography role="status">
              {data.totalCount
                ? data.totalCount.toLocaleString('en-GB') +
                  ' rates · Page ' +
                  page +
                  ' of ' +
                  Math.ceil(data.totalCount / data.pageSize)
                : 'No matching rates.'}
            </Typography>
            <Button
              variant="outlined"
              disabled={busy || dirty || !!failure || !data.totalCount}
              onClick={() =>
                void run(
                  (signal) => client.exportRates(row.id, filters, data.previousRateVersionId, signal),
                  (file) => downloadRates(row.id, file),
                )
              }
            >
              {busy ? 'Downloading…' : 'Download CSV'}
            </Button>
          </Stack>
          {!!data.items.length && (
            <>
              <Typography variant="body2">The CSV includes all matching rows across every page.</Typography>
              <RateComparisonTable rows={data.items} />
              <Stack direction="row" justifyContent="end" spacing={1}>
                <Button disabled={busy || dirty || page === 1} onClick={() => go(page - 1)}>
                  Previous
                </Button>
                <Button
                  disabled={busy || dirty || page * data.pageSize >= data.totalCount}
                  onClick={() => go(page + 1)}
                >
                  Next
                </Button>
              </Stack>
            </>
          )}
        </>
      )}
    </Stack>
  )
}
