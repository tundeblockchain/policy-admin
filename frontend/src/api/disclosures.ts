import type { Answer, Field, Preview } from './questionnaires'
import { kinds } from './questionnaires'
import { validPreview } from './questionnaireChecks'
import { record, text } from './products'

export enum DisclosureOperation {
  Fetch = 1,
  Preview = 2,
  Save = 3,
  Submit = 4,
}

export enum AssessmentOutcome {
  Standard = 1,
  Rated = 2,
  Excluded = 3,
  EvidenceRequired = 4,
  Referred = 5,
  Postponed = 6,
  Declined = 7,
}

export type DisclosureInput = { life: number; answers: Answer[]; declared: boolean; consented: boolean }
export type DisclosureLife = Preview & DisclosureInput & { saved: boolean }
type Assessment = { life: number; outcome: AssessmentOutcome; manualReview: boolean }
export type Submission = { number: number; submittedAt: string; assessments: Assessment[] }
export type Disclosures = {
  revision: number
  canSubmit: boolean
  readOnly: boolean
  canViewAnswers: boolean
  fields: Field[]
  lives: DisclosureLife[]
  submissions: Submission[]
}

function field(x: unknown): x is Field {
  return (
    record(x) &&
    text(x.code) &&
    text(x.label) &&
    Number.isSafeInteger(x.position) &&
    kinds.some((kind) => kind === x.kind) &&
    Array.isArray(x.options) &&
    x.options.every(text) &&
    typeof x.required === 'boolean' &&
    [x.parentCode, x.visibleWhenCode, x.visibleWhenValue].every((key) => key == null || text(key))
  )
}
function life(x: unknown): x is DisclosureLife {
  return (
    record(x) &&
    typeof x.declared === 'boolean' &&
    typeof x.consented === 'boolean' &&
    typeof x.saved === 'boolean' &&
    Number.isSafeInteger(x.life) &&
    validPreview(x)
  )
}
function invalid(): never {
  throw new Error('Unexpected disclosure response')
}
function submission(value: unknown, lives: DisclosureLife[], view: boolean): Submission {
  if (
    !record(value) ||
    typeof value.number !== 'number' ||
    !Number.isSafeInteger(value.number) ||
    value.number < 1 ||
    !text(value.submittedAt) ||
    !Number.isFinite(Date.parse(value.submittedAt)) ||
    !Array.isArray(value.assessments)
  )
    invalid()
  // Never retain assessment details for users without a medical grant.
  const assessments = view
    ? value.assessments.map((item: unknown) => {
        if (
          !record(item) ||
          typeof item.life !== 'number' ||
          !lives.some((l) => l.life === item.life) ||
          typeof item.manualReview !== 'boolean'
        )
          invalid()
        const outcome = Object.values(AssessmentOutcome).find(
          (code) => typeof code === 'number' && AssessmentOutcome[code] === item.outcome,
        )
        if (typeof outcome !== 'number') invalid()
        return { life: item.life, outcome, manualReview: item.manualReview }
      })
    : []
  if (new Set(assessments.map((item) => item.life)).size !== assessments.length) invalid()
  return { number: value.number, submittedAt: value.submittedAt, assessments }
}

export function readDisclosures(
  value: unknown,
  count: number,
  medical: boolean,
  previewLife?: number,
): Disclosures {
  if (
    !record(value) ||
    typeof value.revision !== 'number' ||
    !Number.isSafeInteger(value.revision) ||
    value.revision < 0 ||
    typeof value.canViewAnswers !== 'boolean' ||
    typeof value.canSubmit !== 'boolean' ||
    typeof value.readOnly !== 'boolean' ||
    !Array.isArray(value.fields) ||
    !value.fields.every(field) ||
    !Array.isArray(value.lives) ||
    !value.lives.every(life) ||
    value.lives.length !== count ||
    !Array.isArray(value.submissions)
  )
    invalid()
  const fields: Field[] = value.fields
  const lives: DisclosureLife[] = value.lives
  const canViewAnswers = medical && value.canViewAnswers
  const codes = new Set(fields.map((f) => f.code))
  if (
    codes.size !== fields.length ||
    lives.some((l, index) => l.life !== index + 1 || l.visible.some((v) => !codes.has(v.fieldCode)))
  )
    invalid()
  return {
    revision: value.revision,
    canSubmit: value.canSubmit,
    readOnly: value.readOnly,
    canViewAnswers,
    fields,
    // Even visibility can reveal a stored answer. A blind replacement starts with root fields only.
    lives: lives.map((l) => {
      if (canViewAnswers) return l
      if (previewLife === l.life) return { ...l, answers: [] }
      const visible = fields
        .filter((f) => !f.parentCode && !f.visibleWhenCode)
        .sort((a, b) => a.position - b.position)
        .map((f) => ({ fieldCode: f.code, occurrence: 0 }))
      return { ...l, answers: [], visible, issues: [] }
    }),
    submissions: value.submissions.map((s: unknown) => submission(s, lives, canViewAnswers)),
  }
}
