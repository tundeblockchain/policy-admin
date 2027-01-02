import { allowedFile } from './evidenceFiles'
import { record, text } from './products'
import { LoadingBenefit, TermKind, type Term } from './underwriting'
function number(x: unknown): x is number {
  return typeof x === 'number' && Number.isSafeInteger(x) && x > 0
}
function benefit(x: unknown): x is LoadingBenefit {
  return number(x) && Object.values(LoadingBenefit).includes(x)
}
function termKind(x: unknown): x is TermKind {
  return number(x) && Object.values(TermKind).includes(x)
}
export function validTerms(value: unknown, size: number): value is Term[] {
  return (
    Array.isArray(value) &&
    value.every(
      (t: unknown) =>
        record(t) &&
        number(t.life) &&
        t.life <= size &&
        benefit(t.benefit) &&
        termKind(t.kind) &&
        !(t.kind === TermKind.Remove && t.benefit === LoadingBenefit.Life) &&
        text(t.reason),
    )
  )
}
export function validDetails(value: Record<string, unknown>, size: number) {
  return (
    typeof value.canRenew === 'boolean' &&
    typeof value.canReassign === 'boolean' &&
    (value.maximumBytes === 0 || number(value.maximumBytes)) &&
    Array.isArray(value.assignees) &&
    value.assignees.every((a: unknown) => record(a) && text(a.uid) && text(a.displayName)) &&
    validTerms(value.terms, size) &&
    Array.isArray(value.attachments) &&
    value.attachments.every(
      (f: unknown) =>
        record(f) &&
        number(f.revision) &&
        number(f.relatedRevision) &&
        text(f.fileName) &&
        text(f.mediaType) &&
        allowedFile(f.fileName, f.mediaType),
    )
  )
}
