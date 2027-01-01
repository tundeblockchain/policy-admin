export const limits = {
  minimumEntryAge: 'Minimum entry age',
  maximumEntryAge: 'Maximum entry age',
  maximumExpiryAge: 'Maximum expiry age',
  minimumTermYears: 'Minimum term (years)',
  maximumTermYears: 'Maximum term (years)',
  minimumCoverGbp: 'Minimum life cover (£)',
  maximumCoverGbp: 'Maximum life cover (£)',
  ratePrecision: 'Rate decimal places',
}
export const options = {
  allowSingle: 'Single life',
  allowJointFirstDeath: 'Joint life, first death',
  allowAccelerated: 'Accelerated critical illness',
  allowAdditional: 'Additional critical illness',
  allowZeroRates: 'Allow zero rates',
}
export const illness = {
  minimumCriticalIllnessGbp: 'Minimum illness cover (£)',
  maximumCriticalIllnessGbp: 'Maximum illness cover (£)',
}
export type Settings = Record<keyof typeof limits, number> &
  Record<keyof typeof options, boolean> &
  Record<keyof typeof illness, number | null> & { coverBands: string[]; bandUpperLimitsGbp?: number[] }
export type Draft = Settings & { effectiveFrom: string; effectiveTo: string | null }
export type Version = Draft & {
  productVersionId: string
  status: string
  changedBy: string
  dateModified: string
}
export type Catalog = { defaults: Settings; versions: Version[] }

export function record(x: unknown): x is Record<string, unknown> {
  return !!x && typeof x === 'object' && !Array.isArray(x)
}
export function text(x: unknown): x is string {
  return typeof x === 'string' && !!x.trim()
}
function settings(x: unknown): x is Settings {
  return (
    record(x) &&
    Object.keys(limits).every((k) => Number.isFinite(x[k])) &&
    Object.keys(options).every((k) => typeof x[k] === 'boolean') &&
    Object.keys(illness).every((k) => x[k] === null || Number.isFinite(x[k])) &&
    Array.isArray(x.coverBands) &&
    x.coverBands.every(text) &&
    (x.bandUpperLimitsGbp === undefined ||
      (Array.isArray(x.bandUpperLimitsGbp) &&
        (!x.bandUpperLimitsGbp.length || x.bandUpperLimitsGbp.length === x.coverBands.length - 1) &&
        x.bandUpperLimitsGbp.every(
          (bound, index, all) =>
            typeof bound === 'number' &&
            Number.isFinite(bound) &&
            bound > 0 &&
            (!index || Number(all[index - 1]) < bound),
        )))
  )
}
export function date(x: unknown): x is string {
  return (
    text(x) &&
    /^\d{4}-\d{2}-\d{2}$/.test(x) &&
    Number.isFinite(Date.parse(x)) &&
    new Date(x).toISOString().startsWith(x + 'T')
  )
}
export function version(x: unknown): x is Version {
  return (
    record(x) &&
    date(x.effectiveFrom) &&
    (x.effectiveTo === null || date(x.effectiveTo)) &&
    text(x.productVersionId) &&
    text(x.status) &&
    text(x.changedBy) &&
    text(x.dateModified) &&
    settings(x)
  )
}
export function catalog(x: unknown): x is Catalog {
  return record(x) && settings(x.defaults) && Array.isArray(x.versions) && x.versions.every(version)
}
