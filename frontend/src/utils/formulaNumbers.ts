import { validAmount } from '../api/approvals'
export type NumericKind = 'money' | 'cover' | 'factor' | 'percent' | 'age' | 'term'
export function validNumber(value: string, kind: NumericKind) {
  if (kind === 'money' || kind === 'cover')
    return validAmount(value) || (kind === 'money' && /^0+(\.0{1,2})?$/.test(value))
  const n = Number(value)
  if (kind === 'age' || kind === 'term')
    return /^\d+$/.test(value) && Number.isSafeInteger(n) && (kind === 'age' || n > 0)
  if (!/^\d+(\.\d+)?$/.test(value) || !Number.isFinite(n) || (kind === 'factor' && n <= 0)) return false
  const [units, fraction = ''] = value.split('.')
  const trimmed = fraction.replace(/0+$/, '')
  return JSON.stringify(n) === units.replace(/^0+(?=\d)/, '') + (trimmed ? '.' + trimmed : '')
}
