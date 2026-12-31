import type { Settings, Draft } from '../api/products'
import { validAmount } from '../api/approvals'

export function validCoverAmounts(data: ProductForm) {
  const amounts = [data.minimumCoverGbp, data.maximumCoverGbp]
  if (data.allowAccelerated || data.allowAdditional)
    amounts.push(data.minimumCriticalIllnessGbp, data.maximumCriticalIllnessGbp)
  return amounts.every(validAmount)
}
type Field<K extends keyof Settings> = K extends 'coverBands'
  ? string
  : Settings[K] extends boolean
    ? boolean
    : string
export type ProductForm = { [K in keyof Settings]: Field<K> } & { effectiveFrom: string; effectiveTo: string }
export function initialForm(config: Settings): ProductForm {
  return {
    effectiveFrom: '',
    effectiveTo: '',
    minimumEntryAge: String(config.minimumEntryAge),
    maximumEntryAge: String(config.maximumEntryAge),
    maximumExpiryAge: String(config.maximumExpiryAge),
    minimumTermYears: String(config.minimumTermYears),
    maximumTermYears: String(config.maximumTermYears),
    minimumCoverGbp: String(config.minimumCoverGbp),
    maximumCoverGbp: String(config.maximumCoverGbp),
    minimumCriticalIllnessGbp: String(config.minimumCriticalIllnessGbp ?? ''),
    maximumCriticalIllnessGbp: String(config.maximumCriticalIllnessGbp ?? ''),
    ratePrecision: String(config.ratePrecision),
    allowSingle: config.allowSingle,
    allowJointFirstDeath: config.allowJointFirstDeath,
    allowAccelerated: config.allowAccelerated,
    allowAdditional: config.allowAdditional,
    allowZeroRates: config.allowZeroRates,
    coverBands: config.coverBands.join(', '),
  }
}
export function createDraft(data: ProductForm): Draft {
  const enabled = data.allowAccelerated || data.allowAdditional
  return {
    ...data,
    effectiveTo: data.effectiveTo || null,
    minimumEntryAge: Number(data.minimumEntryAge),
    maximumEntryAge: Number(data.maximumEntryAge),
    maximumExpiryAge: Number(data.maximumExpiryAge),
    minimumTermYears: Number(data.minimumTermYears),
    maximumTermYears: Number(data.maximumTermYears),
    minimumCoverGbp: Number(data.minimumCoverGbp),
    maximumCoverGbp: Number(data.maximumCoverGbp),
    minimumCriticalIllnessGbp: enabled ? Number(data.minimumCriticalIllnessGbp) : null,
    maximumCriticalIllnessGbp: enabled ? Number(data.maximumCriticalIllnessGbp) : null,
    ratePrecision: Number(data.ratePrecision),
    coverBands: data.coverBands.split(',').map((code) => code.trim()),
  }
}
export function formatDate(date: string) {
  return new Date(date).toLocaleDateString('en-GB', { dateStyle: 'long', timeZone: 'UTC' })
}
