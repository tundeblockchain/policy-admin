import { useCallback } from 'react'
import { Alert, Button, Card, CardActionArea, Chip, Stack, Typography } from '@mui/material'
import { Link, useSearchParams } from 'react-router'
import type { QueueClient, CaseSummary } from '../api/underwritingQueue'
import { useConfiguration } from '../state/useConfiguration'
import { decisions } from '../state/underwritingLabels'
import { filters, type Filter } from '../state/underwritingQueue'
import { FormulaSelect } from '../components/FormulaFields'
import { focusHeading } from '../utils/focusHeading'

function CaseCard({ item }: { item: CaseSummary }) {
  const status = item.accepted ? 'Offer accepted' : item.offered ? 'Offered' : decisions[item.decision]
  return (
    <Card variant="outlined">
      <CardActionArea component={Link} to={'/quotes?quote=' + item.quoteReference} sx={{ p: 2 }}>
        <Stack spacing={1}>
          <Stack direction="row" useFlexGap spacing={1} flexWrap="wrap" alignItems="center">
            <Typography variant="h3">{item.applicationReference}</Typography>
            <Chip color="primary" label={status} />
            {item.pendingApproval && <Chip color="warning" label="Awaiting approval" />}
            {item.review && <Chip label="Manual review" />}
          </Stack>
          <Typography>
            {item.mine ? 'Assigned to me' : item.assignedTo ? 'Assigned to ' + item.assignedTo : 'Unassigned'}{' '}
            · {item.quoteReference}
          </Typography>
          {item.evidenceCount > 0 && (
            <Typography color={item.overdueCount ? 'warning.main' : 'text.secondary'}>
              Outstanding evidence {item.evidenceCount} · Overdue {item.overdueCount}
            </Typography>
          )}
        </Stack>
      </CardActionArea>
    </Card>
  )
}

const firstPage = 1
export function UnderwritingQueue({ client }: { client: QueueClient }) {
  const [query, setQuery] = useSearchParams()
  const parsed = Number(query.get('page'))
  const page = Number.isSafeInteger(parsed) && parsed >= firstPage ? parsed : firstPage
  const filter = filters.find((f) => String(f.value) === query.get('filter')) ?? filters[0]
  const navigate = (next: number, key: string = String(filter.value)) => {
    void setQuery({ page: String(next), filter: key })
  }
  return (
    <Stack spacing={2} sx={{ mt: 3 }}>
      <Typography>Open a case in Quote 360°, then choose Open application and Underwriting.</Typography>
      <FormulaSelect
        label="Filter cases"
        options={filters.map((f) => [String(f.value), f.label])}
        value={String(filter.value)}
        change={(key) => navigate(firstPage, key)}
      />
      <Page
        key={page + '-' + filter.value}
        client={client}
        page={page}
        filter={filter.value}
        navigate={navigate}
      />
    </Stack>
  )
}
type Props = {
  client: QueueClient
  page: number
  filter: Filter
  navigate: (page: number) => void
}
function Page({ client, page, filter, navigate }: Props) {
  const load = useCallback((signal: AbortSignal) => client(page, filter, signal), [client, page, filter])
  const { mount, retry, data, failure, reload } = useConfiguration(load)
  // The server applies this filter to the entire scoped queue before selecting a page.
  const rows = data?.items
  return (
    <Stack key={retry} ref={mount} spacing={2}>
      {failure ? (
        <Alert
          severity="error"
          ref={focusHeading}
          tabIndex={-1}
          action={<Button onClick={reload}>Retry</Button>}
        >
          {failure}
        </Alert>
      ) : !rows ? (
        <Typography role="status">Loading cases…</Typography>
      ) : (
        <>
          <Stack direction="row" useFlexGap flexWrap="wrap" alignItems="center" spacing={1}>
            <Typography role="status">
              Page {page} · {rows.length} matching
            </Typography>
            <Button disabled={page === firstPage} onClick={() => navigate(page - 1)}>
              Previous page
            </Button>
            <Button disabled={!data?.hasMore} onClick={() => navigate(page + 1)}>
              Next page
            </Button>
            <Button onClick={reload}>Refresh</Button>
          </Stack>
          {!rows.length && <Typography>No matching cases on this page.</Typography>}
          {rows.map((item) => (
            <CaseCard key={item.applicationReference} item={item} />
          ))}
        </>
      )}
    </Stack>
  )
}
