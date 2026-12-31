import { validReference } from './customer'

export const typeLabels = {
  Spouse: 'Spouse',
  Partner: 'Partner',
  Parent: 'Parent',
  Child: 'Child',
  Dependant: 'Dependant',
  DependsOn: 'Depends on',
}
export type RelationshipType = keyof typeof typeLabels
export type RelationshipInput = {
  relatedReference: string
  type: RelationshipType
  effectiveFrom: string
  effectiveUntilExclusive: string | null
}
export type PersonalRelationship = RelationshipInput & {
  id: string
  displayName: string
  revision: string
}

export function validType(value: unknown): value is RelationshipType {
  return typeof value === 'string' && Object.hasOwn(typeLabels, value)
}

function validDate(value: unknown): value is string {
  return (
    typeof value === 'string' &&
    /^\d{4}-\d{2}-\d{2}$/.test(value) &&
    Number.isFinite(Date.parse(value)) &&
    new Date(value).toISOString().startsWith(value)
  )
}

export function validRelationshipId(value: unknown): value is string {
  return typeof value === 'string' && /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(value)
}

function validRow(value: unknown, reference: string): value is PersonalRelationship {
  if (!value || typeof value !== 'object') return false
  return (
    'id' in value &&
    validRelationshipId(value.id) &&
    'revision' in value &&
    typeof value.revision === 'string' &&
    /^\d+$/.test(value.revision) &&
    'displayName' in value &&
    typeof value.displayName === 'string' &&
    !!value.displayName.trim() &&
    'relatedReference' in value &&
    validReference(value.relatedReference) &&
    value.relatedReference !== reference &&
    'type' in value &&
    validType(value.type) &&
    'effectiveFrom' in value &&
    validDate(value.effectiveFrom) &&
    'effectiveUntilExclusive' in value &&
    (value.effectiveUntilExclusive === null ||
      (validDate(value.effectiveUntilExclusive) && value.effectiveUntilExclusive > value.effectiveFrom))
  )
}

export function validRelationships(value: unknown, reference: string): value is PersonalRelationship[] {
  return (
    Array.isArray(value) &&
    value.every((item: unknown): item is PersonalRelationship => validRow(item, reference)) &&
    new Set(value.map((item) => item.id)).size === value.length
  )
}
