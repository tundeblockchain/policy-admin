import { Chip, Table, TableContainer, TableHead, TableRow, TableCell, TableBody } from '@mui/material'
import { zero, type RateComparison } from '../api/rateReview'

const headings = [
  'First life',
  'Second life',
  'Term',
  'Benefit',
  'Band',
  'Annual rate',
  'Previous rate',
  'Change',
]
function life(age: number, smoker: boolean) {
  return String(age) + ' · ' + (smoker ? 'Smoker' : 'Non-smoker')
}
function Change({ row }: { row: RateComparison }) {
  if (row.previousRate === null) return <>No match</>
  const change = row.percentageChange
  if (change === null) return <>Zero baseline</>
  if (zero(change)) return <>0.00%</>
  const increase = !change.startsWith('-')
  return (
    <Chip
      variant="outlined"
      color={increase ? 'warning' : 'primary'}
      label={(increase ? '+' : '') + change + '%'}
    />
  )
}
export function RateComparisonTable({ rows }: { rows: RateComparison[] }) {
  return (
    <TableContainer tabIndex={0} role="region" aria-label="Annual rate comparison">
      <Table size="small" aria-label="Annual rates" sx={{ fontVariantNumeric: 'tabular-nums' }}>
        <TableHead>
          <TableRow>
            {headings.map((heading) => (
              <TableCell key={heading} scope="col">
                {heading}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((row) => {
            const { firstAge, firstSmoker, secondAge, secondSmoker, termYears, benefitCode, coverBand } = row
            const id = JSON.stringify([
              firstAge,
              firstSmoker,
              secondAge,
              secondSmoker,
              termYears,
              benefitCode,
              coverBand,
            ])
            return (
              <TableRow key={id} hover>
                <TableCell>{life(firstAge, firstSmoker)}</TableCell>
                <TableCell>
                  {secondAge === null || secondSmoker === null ? 'Single' : life(secondAge, secondSmoker)}
                </TableCell>
                <TableCell>{termYears} years</TableCell>
                <TableCell>{benefitCode}</TableCell>
                <TableCell>{coverBand}</TableCell>
                <TableCell>{row.annualRate}</TableCell>
                <TableCell>{row.previousRate ?? '—'}</TableCell>
                <TableCell>
                  <Change row={row} />
                </TableCell>
              </TableRow>
            )
          })}
        </TableBody>
      </Table>
    </TableContainer>
  )
}
