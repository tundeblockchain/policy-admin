import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material'
import { benefitNames } from '../api/formulas'
import type { Revision } from '../api/quoteHistory'
import { QuoteStatus } from '../api/quoteCodes'
import { customerReferences, expiryTime, pounds } from '../state/savedQuotes'
import { focusHeading } from '../utils/focusHeading'
import { formatDate } from '../utils/productForm'

const fields: [string, (row: Revision) => string][] = [
  ['Status', (row) => QuoteStatus[row.status]],
  ['Type', (row) => row.input.kind + ' · Revision ' + row.revision],
  ['Life basis', (row) => (row.input.secondLife ? 'Joint' : 'Single')],
  ['Customers', (row) => customerReferences(row.input).join(' / ') || 'Anonymous'],
  ['Start date', (row) => formatDate(row.input.proposedStartDate)],
  ['Term', (row) => row.input.termYears + ' years'],
  ['Life cover', (row) => pounds(row.input.lifeCoverGbp)],
  [
    'Critical illness',
    ({ input }) =>
      input.criticalIllness && input.criticalIllnessGbp != null
        ? benefitNames[input.criticalIllness] + ' · ' + pounds(input.criticalIllnessGbp)
        : 'None',
  ],
  ['Annual premium', (row) => pounds(row.quote.annualGbp)],
  ['Frequency', (row) => row.input.frequency],
  ['Regular payment', (row) => pounds(row.quote.regularInstalmentGbp)],
  ['Final payment', (row) => pounds(row.quote.lastInstalmentGbp)],
  ['Expiry (UK)', (row) => expiryTime(new Date(row.expiresAt))],
]

export function QuoteComparison({ rows }: { rows: Revision[] }) {
  return (
    <Paper sx={{ p: 2, minWidth: 0 }}>
      <Typography variant="h2" tabIndex={-1} ref={focusHeading}>
        Compare quotes
      </Typography>
      <TableContainer role="region" aria-label="Quote comparison" tabIndex={0}>
        <Table aria-label="Selected quotations">
          <TableHead>
            <TableRow>
              <TableCell>Terms</TableCell>
              {rows.map((row) => (
                <TableCell key={row.quote.reference} sx={{ whiteSpace: 'nowrap', color: 'primary.main' }}>
                  {row.quote.reference}
                </TableCell>
              ))}
            </TableRow>
          </TableHead>
          <TableBody>
            {fields.map(([name, read]) => (
              <TableRow
                key={name}
                sx={{ bgcolor: name === 'Annual premium' ? 'action.selected' : undefined }}
              >
                <TableCell component="th" scope="row" sx={{ fontWeight: 700 }}>
                  {name}
                </TableCell>
                {rows.map((row) => (
                  <TableCell key={row.quote.reference}>{read(row)}</TableCell>
                ))}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Paper>
  )
}
