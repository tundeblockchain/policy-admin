import type { BatchInput, Benefit } from '../api/formulas'
export function newScenario() {
  return {
    key: crypto.randomUUID(),
    start: '',
    firstAge: '',
    firstSmoker: '',
    secondAge: '',
    secondSmoker: '',
    term: '',
    frequency: '',
    basis: '',
    lifeBand: '',
    lifeCover: '',
    illness: '',
    illnessBand: '',
    illnessCover: '',
  }
}
export type ScenarioForm = ReturnType<typeof newScenario>
type Illness = Exclude<Benefit, 'Life'>
export function scenarioInput(row: ScenarioForm): BatchInput['scenarios'][number] {
  const joint = row.basis === 'Joint'
  const illness = row.illness
  const hasIllness = (value: string): value is Illness =>
    value === 'CriticalIllnessAdditional' || value === 'CriticalIllnessAccelerated'
  return {
    proposedStartDate: row.start,
    firstAge: Number(row.firstAge),
    firstSmoker: row.firstSmoker === 'yes',
    secondAge: joint ? Number(row.secondAge) : null,
    secondSmoker: joint ? row.secondSmoker === 'yes' : null,
    termYears: Number(row.term),
    frequency: row.frequency === 'Annual' ? 'Annual' : 'Monthly',
    covers: [
      { benefitCode: 'Life', coverBand: row.lifeBand, coverGbp: Number(row.lifeCover) },
      ...(hasIllness(illness)
        ? [{ benefitCode: illness, coverBand: row.illnessBand, coverGbp: Number(row.illnessCover) }]
        : []),
    ],
  }
}
