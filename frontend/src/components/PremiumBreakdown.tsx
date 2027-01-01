import { Alert, Box, Chip, Divider, Paper, Stack, Typography } from '@mui/material'
import { benefitNames, type Formula } from '../api/formulas'
import { groupScenarios, type Detail } from '../api/simulationDetail'
import { formatDate } from '../utils/productForm'
import { focusHeading } from '../utils/focusHeading'
import { fieldGrid } from './FormulaFields'
import { reference } from '../utils/questionnaireReferences'
const gbp = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })
const life = (age: number, smoker: boolean) => String(age) + (smoker ? ' smoker' : ' non-smoker')
type Props = { detail: Detail; formulas: Formula[] }
export function PremiumBreakdown({ detail, formulas }: Props) {
  const { batch, scenarios, results, covers, benefits } = detail
  const getCovers = groupScenarios(covers),
    getResults = groupScenarios(results),
    getBenefits = groupScenarios(benefits)
  return (
    <Stack spacing={2} sx={{ overflowWrap: 'anywhere' }}>
      <Typography variant="h2" tabIndex={-1} ref={focusHeading}>
        Saved comparison
      </Typography>
      <Typography>
        {formatDate(batch.dateModified)} · {reference('CMP', batch.batchId)}
      </Typography>
      {scenarios.map((s, index) => (
        <Stack key={s.scenarioId} spacing={1}>
          <Typography variant="h3">
            Scenario {index + 1} · {s.frequency}
          </Typography>
          <Typography>
            {formatDate(s.proposedStartDate)} · {s.termYears} years · {life(s.firstAge, s.firstSmoker)}
            {s.secondAge !== null && s.secondSmoker !== null
              ? ' and ' + life(s.secondAge, s.secondSmoker)
              : ''}
          </Typography>
          {getCovers(s.scenarioId).map((c) => (
            <Typography key={c.benefitCode}>
              {benefitNames[c.benefitCode]} · {gbp.format(c.coverGbp)} · Band {c.coverBand}
            </Typography>
          ))}
          <Box sx={fieldGrid}>
            {[false, true].map((proposed) => {
              const outcome = getResults(s.scenarioId).find((r) => r.isProposed === proposed)
              const id = proposed ? batch.proposedFormulaVersionId : batch.currentFormulaVersionId
              const formula = formulas.find((f) => f.formulaVersionId === id)
              const lines = getBenefits(s.scenarioId).filter((b) => b.isProposed === proposed)
              return (
                <Stack component={Paper} key={String(proposed)} spacing={1} sx={{ p: 2, minWidth: 0 }}>
                  <Chip
                    label={proposed ? 'Proposed' : 'Current'}
                    color={proposed ? 'primary' : 'default'}
                    sx={{ alignSelf: 'start' }}
                  />
                  {!outcome || !formula ? (
                    <Alert severity="error">Unavailable breakdown</Alert>
                  ) : outcome.failureCode !== null ? (
                    <Alert severity="warning">
                      {outcome.failureCode === 'MissingJointRate'
                        ? 'Missing joint-life rate. No premium calculated.'
                        : outcome.failureCode.replace(/([a-z])([A-Z])/g, '$1 $2') +
                          '. No premium calculated.'}
                    </Alert>
                  ) : (
                    <>
                      <Typography variant="h2">{gbp.format(outcome.annualGbp)} annually</Typography>
                      {s.frequency === 'Monthly' && (
                        <>
                          <Typography>
                            Regular monthly payment · {gbp.format(outcome.regularInstalmentGbp)}
                          </Typography>
                          <Typography>Final payment · {gbp.format(outcome.lastInstalmentGbp)}</Typography>
                        </>
                      )}
                      <Divider />
                      {lines.map((b) => (
                        <Box key={b.benefitCode}>
                          <Typography fontWeight="bold">
                            {benefitNames[b.benefitCode]} · {gbp.format(b.totalGbp)}
                          </Typography>
                          <Typography>
                            Rate {b.annualRate} per £1,000 · Base {gbp.format(b.baseGbp)}
                          </Typography>
                          <Typography>
                            Medical {gbp.format(b.medicalLoadingGbp)} · Occupational{' '}
                            {gbp.format(b.occupationalLoadingGbp)}
                          </Typography>
                          <Typography>
                            Fee {gbp.format(b.feeGbp)} · Minimum adjustment{' '}
                            {gbp.format(b.minimumAdjustmentGbp)}
                          </Typography>
                        </Box>
                      ))}
                      <Typography>
                        Policy fee {gbp.format(formula.policyFeeGbp)} · Minimum adjustment{' '}
                        {gbp.format(outcome.policyMinimumAdjustmentGbp)}
                      </Typography>
                    </>
                  )}
                  <Typography variant="body2">Formula {reference('FRM', id)}</Typography>
                  <Typography variant="body2">
                    Rates{' '}
                    {reference('RAT', proposed ? batch.proposedRateVersionId : batch.currentRateVersionId)}
                  </Typography>
                </Stack>
              )
            })}
          </Box>
        </Stack>
      ))}
      <Typography variant="body2">
        Component amounts are displayed to the nearest penny. Totals use the original precision.
      </Typography>
    </Stack>
  )
}
