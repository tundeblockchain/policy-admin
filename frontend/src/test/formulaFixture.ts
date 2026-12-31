import { version } from './productFixture'
import type { FormulaInput, Batch, Formula } from '../api/formulas'
import type { Detail } from '../api/simulationDetail'

export const product = { ...version, allowAccelerated: false, allowAdditional: false }
const { productVersionId, changedBy, dateModified } = product
export const defaults: FormulaInput = {
  productVersionId,
  policyFeeGbp: 0,
  minimumAnnualGbp: 0,
  rounding: 'AwayFromZero',
  benefits: [
    {
      benefitCode: 'Life',
      rateMultiplier: 1,
      medicalLoadingPercent: 0,
      occupationalLoadingPercent: 0,
      annualFeeGbp: 0,
      minimumAnnualGbp: 0,
    },
  ],
}
export const formula: Formula = { ...defaults, formulaVersionId: 'formula', changedBy, dateModified }
export const rate = {
  rateVersionId: 'rates',
  productVersionId,
  effectiveFrom: product.effectiveFrom,
  effectiveTo: null,
  status: 'Published',
  rowCount: 2,
}
export const batch: Batch = {
  productVersionId,
  batchId: 'batch',
  changedBy,
  dateModified,
  currentFormulaVersionId: 'formula',
  currentRateVersionId: 'rates',
  proposedFormulaVersionId: 'formula',
  proposedRateVersionId: 'other',
}
const scenarioId = 'test'
export const saved: Detail = {
  batch,
  scenarios: [
    {
      scenarioId,
      proposedStartDate: '2030-01-01',
      firstAge: 35,
      firstSmoker: false,
      secondAge: 36,
      secondSmoker: true,
      termYears: 20,
      frequency: 'Monthly',
    },
  ],
  covers: [{ scenarioId, coverGbp: 250000, coverBand: 'A', benefitCode: 'Life' }],
  results: [
    {
      scenarioId,
      isProposed: false,
      failureCode: null,
      annualGbp: 350,
      regularInstalmentGbp: 29.17,
      lastInstalmentGbp: 29.13,
      policyMinimumAdjustmentGbp: 0,
    },
    {
      scenarioId,
      isProposed: true,
      failureCode: 'MissingJointRate',
      annualGbp: null,
      regularInstalmentGbp: null,
      lastInstalmentGbp: null,
      policyMinimumAdjustmentGbp: null,
    },
  ],
  benefits: [
    {
      scenarioId,
      isProposed: false,
      benefitCode: 'Life',
      annualRate: '1.0000000000000001',
      baseGbp: 350,
      medicalLoadingGbp: 0,
      occupationalLoadingGbp: 0,
      feeGbp: 0,
      minimumAdjustmentGbp: 0,
      totalGbp: 350,
    },
  ],
}
