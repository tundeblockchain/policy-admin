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
export type ProductForm = { [K in Exclude<keyof Settings, 'bandUpperLimitsGbp'>]: Field<K> } & {
  effectiveFrom: string
  effectiveTo: string
  bandUpperLimitsGbp: string[]
}
export function bandCodes(input: string) {
  return input.split(',').map((code) => code.trim())
}
export function bandError(data: ProductForm) {
  const codes = bandCodes(data.coverBands)
  if (!codes.every(Boolean) || new Set(codes).size !== codes.length)
    return 'Enter distinct, non-empty band codes.'
  const limits = data.bandUpperLimitsGbp
  // The final band covers all remaining eligible amounts. It has no further threshold.
  if (limits.length !== codes.length - 1 || !limits.every(validAmount))
    return 'Enter a positive upper limit to the penny for each band except the last.'
  if (limits.some((value, i) => i > 0 && Number(value) <= Number(limits[i - 1])))
    return 'Each limit must be higher than the previous limit.'
}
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
    bandUpperLimitsGbp: config.coverBands
      .slice(0, -1)
      .map((_, i) => String(config.bandUpperLimitsGbp?.[i] ?? '')),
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
    coverBands: bandCodes(data.coverBands),
    bandUpperLimitsGbp: data.bandUpperLimitsGbp.map(Number),
  }
}
export function formatDate(date: string) {
  return new Date(date).toLocaleDateString('en-GB', { dateStyle: 'long', timeZone: 'UTC' })
}
