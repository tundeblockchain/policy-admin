export const transactions = {
  UnderwritingDecision: 'Underwriting decision',
  UnderwritingOverride: 'Underwriting override',
  ClaimDecision: 'Claim decision',
  ClaimPayment: 'Claim payment',
  ProductPublication: 'Product publication',
  RateChange: 'Rate change',
  LargeRefund: 'Large refund',
  BackdatedPolicyChange: 'Backdated policy change',
}
export type Transaction = keyof typeof transactions
export type Proposal = { transaction: Transaction; description: string; amount: number | null }
export type Approval = Proposal & {
  id: string
  status: 'Pending' | 'Approved' | 'Rejected' | 'Referred' | 'Withdrawn'
  revision: number
  changedBy: string
  dateModified: string
  reason: string | null
  canRefer: boolean
  canReject: boolean
  canWithdraw: boolean
  canResubmit: boolean
  maker: string
  checker: string | null
  canApprove: boolean
}

export function isTransaction(value: unknown): value is Transaction {
  return typeof value === 'string' && Object.hasOwn(transactions, value)
}
export function needsAmount(transaction: Transaction) {
  return [
    'UnderwritingDecision',
    'UnderwritingOverride',
    'ClaimDecision',
    'ClaimPayment',
    'LargeRefund',
  ].includes(transaction)
}

const gbpDecimals = 2
const pencePerPound = 10 ** gbpDecimals
const maxDescriptionLength = 500

export function validAmount(input: string) {
  if (!/^\d+(\.\d{1,2})?$/.test(input)) return false
  const [whole, fraction = ''] = input.split('.')
  const amount = Number(input)
  const exact = whole.replace(/^0+(?=\d)/, '') + '.' + fraction.padEnd(gbpDecimals, '0')
  // JSON may shorten a large decimal even when toFixed(2) matches the input.
  const [units, pence = ''] = JSON.stringify(amount).split('.')
  const serialized = units + '.' + pence.padEnd(gbpDecimals, '0')
  return (
    amount > 0 &&
    Number.isSafeInteger(Math.round(amount * pencePerPound)) &&
    amount.toFixed(gbpDecimals) === exact &&
    serialized === exact
  )
}

export function validDescription(input: string) {
  return (
    !!input.trim() &&
    input.length <= maxDescriptionLength &&
    !Array.from(input).some((char) => /\p{Cc}/u.test(char))
  )
}
function text(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0
}
export function isApproval(row: unknown): row is Approval {
  if (!row || typeof row !== 'object') return false
  return (
    'id' in row &&
    text(row.id) &&
    'transaction' in row &&
    isTransaction(row.transaction) &&
    'description' in row &&
    text(row.description) &&
    'maker' in row &&
    text(row.maker) &&
    'amount' in row &&
    (row.amount === null
      ? !needsAmount(row.transaction)
      : typeof row.amount === 'number' && validAmount(String(row.amount))) &&
    'status' in row &&
    'checker' in row &&
    'revision' in row &&
    typeof row.revision === 'number' &&
    Number.isSafeInteger(row.revision) &&
    row.revision > 0 &&
    'changedBy' in row &&
    text(row.changedBy) &&
    'dateModified' in row &&
    text(row.dateModified) &&
    Number.isFinite(Date.parse(row.dateModified)) &&
    'reason' in row &&
    (row.reason === null || text(row.reason)) &&
    'canRefer' in row &&
    typeof row.canRefer === 'boolean' &&
    'canReject' in row &&
    typeof row.canReject === 'boolean' &&
    'canWithdraw' in row &&
    typeof row.canWithdraw === 'boolean' &&
    'canResubmit' in row &&
    typeof row.canResubmit === 'boolean' &&
    'canApprove' in row &&
    typeof row.canApprove === 'boolean' &&
    (row.status === 'Pending' || !(row.canApprove || row.canReject || row.canRefer || row.canWithdraw)) &&
    (row.status === 'Referred' || !row.canResubmit) &&
    ((row.status === 'Pending' && row.checker === null) ||
      (row.status === 'Withdrawn' && row.checker === null) ||
      (row.status === 'Rejected' && text(row.reason) && text(row.checker)) ||
      (row.status === 'Referred' && text(row.checker)) ||
      (row.status === 'Approved' && (row.checker === null || text(row.checker))))
  )
}
