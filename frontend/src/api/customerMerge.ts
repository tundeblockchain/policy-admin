import { hasReference, isCustomer, type Customer } from './customer'

export const mergeFields = {
  'personal.title': 'Title',
  'personal.givenNames': 'Given names',
  'personal.surname': 'Surname',
  'personal.dateOfBirth': 'Date of birth',
  'personal.nationality': 'Nationality',
  'personal.countryOfBirth': 'Country of birth',
  'personal.countryOfResidence': 'Country of residence',
  'employment.occupation': 'Occupation',
  'employment.status': 'Employment status',
  'employment.employer': 'Employer',
  'contact.email': 'Email',
  'contact.mobile': 'Mobile',
  'contact.telephone': 'Telephone',
  'contact.preferredMethod': 'Preferred contact method',
  'contact.marketingEmail': 'Email marketing',
  'contact.marketingSms': 'SMS marketing',
  'contact.marketingPhone': 'Phone marketing',
  'contact.marketingPost': 'Post marketing',
  'addresses.Residential': 'Residential address history',
  'addresses.Correspondence': 'Correspondence address history',
}
export type Field = keyof typeof mergeFields
export type Source = 'survivor' | 'duplicate'
export type Choices = Partial<Record<Field, Source>>
export type Pair = { survivor: string; duplicate: string }
export type Comparison = {
  survivor: Customer
  duplicate: Customer
  survivorRevision: string
  duplicateRevision: string
  fields: Field[]
}
export type Proposal = Pair &
  Pick<Comparison, 'survivorRevision' | 'duplicateRevision'> & { choices: Choices }
export type MergeReview = {
  id: string
  revision: string
  makerName: string
  canDecide: boolean
  choices: Choices
  comparison: Comparison | null
}
export type MergeDecision = { id: string; revision: string; action: 'approve' | 'reject'; reason?: string }
function text(value: unknown): value is string {
  return typeof value === 'string' && Boolean(value.trim())
}
function object(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && !!value && !Array.isArray(value)
}
function known(field: unknown): field is Field {
  return text(field) && Object.hasOwn(mergeFields, field)
}
function customer(value: unknown): value is Customer {
  return hasReference(value) && isCustomer(value, value.reference)
}
export function comparison(row: unknown): row is Comparison {
  return (
    object(row) &&
    customer(row.survivor) &&
    customer(row.duplicate) &&
    row.survivor.reference !== row.duplicate.reference &&
    text(row.survivorRevision) &&
    text(row.duplicateRevision) &&
    Array.isArray(row.fields) &&
    row.fields.every(known) &&
    new Set(row.fields).size === row.fields.length
  )
}
export function review(row: unknown): row is MergeReview {
  if (
    !object(row) ||
    !text(row.id) ||
    !/^[1-9]\d*$/.test(row.id) ||
    !text(row.revision) ||
    !text(row.makerName) ||
    typeof row.canDecide !== 'boolean'
  )
    return false
  const choices = row.choices
  if (
    !object(choices) ||
    !Object.entries(choices).every(([key, v]) => known(key) && (v === 'survivor' || v === 'duplicate'))
  )
    return false
  if (row.comparison === null) return !row.canDecide
  return (
    comparison(row.comparison) &&
    row.comparison.fields.length === Object.keys(choices).length &&
    row.comparison.fields.every((field) => Object.hasOwn(choices, field))
  )
}
