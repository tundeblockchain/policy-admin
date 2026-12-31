export type Summary = { reference: string; givenNames: string; surname: string }

export type Relationship = { reference: string; displayName: string; roles: string[] }

export function isRelationship(row: unknown): row is Relationship {
  return (
    hasReference(row) &&
    fields(row, ['displayName']) &&
    'roles' in row &&
    Array.isArray(row.roles) &&
    row.roles.length > 0 &&
    row.roles.every((role: unknown) => typeof role === 'string' && !!role.trim())
  )
}

export const marketing = [
  ['marketingEmail', 'Email'],
  ['marketingSms', 'SMS'],
  ['marketingPhone', 'Phone'],
  ['marketingPost', 'Post'],
] as const
export type Details = {
  personal: {
    title: string
    givenNames: string
    surname: string
    dateOfBirth: string
    nationality: string
    countryOfBirth: string
    countryOfResidence: string
  }
  employment: { occupation: string | null; status: string; employer: string | null }
  contact: {
    email: string | null
    mobile: string | null
    telephone: string | null
    preferredMethod: string | null
  } & Record<(typeof marketing)[number][0], boolean | null>
}
export type Move = {
  address: {
    line1: string
    line2: string | null
    town: string
    county: string | null
    postcode: string
    country: string
  }
  effectiveFrom: string
}
export type Registration = Move & { details: Details }
export type Customer = {
  reference: string
  details: Details
  checks: { identityStatus: string; screeningStatus: string }
  addresses: (Move & {
    customerReference: string
    use: 'Residential' | 'Correspondence'
    source: 'Manual' | 'PostcodeLookup'
    effectiveUntilExclusive: string | null
  })[]
}

function record(value: unknown): value is Record<string, unknown> {
  return !!value && typeof value === 'object' && !Array.isArray(value)
}
function fields(
  value: unknown,
  required: string[],
  optional: string[] = [],
): value is Record<string, unknown> {
  return (
    record(value) &&
    required.every((k) => typeof value[k] === 'string' && value[k].trim()) &&
    optional.every((k) => value[k] === null || typeof value[k] === 'string')
  )
}
export function validReference(value: unknown): value is string {
  return typeof value === 'string' && /^CUS-\d{6,}$/.test(value)
}
export function hasReference(value: unknown): value is { reference: string } {
  return record(value) && validReference(value.reference)
}
export function isSummary(value: unknown): value is Summary {
  return hasReference(value) && fields(value, ['givenNames', 'surname'])
}
function date(value: unknown) {
  return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value) && Number.isFinite(Date.parse(value))
}
export function isCustomer(value: unknown, reference: string): value is Customer {
  if (!record(value) || value.reference !== reference || !record(value.details)) return false
  const { personal, employment, contact } = value.details
  return (
    fields(personal, [
      'title',
      'givenNames',
      'surname',
      'nationality',
      'countryOfBirth',
      'countryOfResidence',
    ]) &&
    date(personal.dateOfBirth) &&
    fields(employment, ['status'], ['occupation', 'employer']) &&
    fields(contact, [], ['email', 'mobile', 'telephone', 'preferredMethod']) &&
    marketing.every(([k]) => contact[k] === null || typeof contact[k] === 'boolean') &&
    fields(value.checks, ['identityStatus', 'screeningStatus']) &&
    Array.isArray(value.addresses) &&
    value.addresses.every(
      (row: unknown) =>
        record(row) &&
        row.customerReference === reference &&
        (row.use === 'Residential' || row.use === 'Correspondence') &&
        (row.source === 'Manual' || row.source === 'PostcodeLookup') &&
        date(row.effectiveFrom) &&
        (row.effectiveUntilExclusive === null || date(row.effectiveUntilExclusive)) &&
        fields(row.address, ['line1', 'town', 'postcode', 'country'], ['line2', 'county']),
    )
  )
}
