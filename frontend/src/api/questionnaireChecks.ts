import { record, text } from './products'
import { kinds, operators, outcomes, type Preview, type Catalogue } from './questionnaires'

function contains(choices: readonly string[], value: unknown) {
  return text(value) && choices.includes(value)
}
function list(value: unknown, test: (item: unknown) => boolean) {
  return Array.isArray(value) && value.every(test)
}
function optional(value: unknown) {
  return value === null || text(value)
}
function stamp(value: unknown) {
  return (
    record(value) &&
    text(value.changedBy) &&
    text(value.dateModified) &&
    Number.isFinite(Date.parse(value.dateModified)) &&
    text(value.questionnaireVersionId)
  )
}
function field(x: unknown) {
  return (
    record(x) &&
    text(x.code) &&
    text(x.label) &&
    Number.isSafeInteger(x.position) &&
    contains(kinds, x.kind) &&
    list(x.options, text) &&
    typeof x.required === 'boolean' &&
    optional(x.parentCode) &&
    optional(x.visibleWhenCode) &&
    optional(x.visibleWhenValue)
  )
}
function rule(x: unknown) {
  return (
    record(x) &&
    text(x.code) &&
    Number.isSafeInteger(x.position) &&
    text(x.fieldCode) &&
    contains(operators, x.operator) &&
    text(x.operand) &&
    contains(outcomes, x.outcome) &&
    text(x.reason)
  )
}
function visible(x: unknown) {
  return record(x) && text(x.fieldCode) && Number.isSafeInteger(x.occurrence)
}
function answer(x: unknown) {
  return record(x) && visible(x) && list(x.values, text)
}
export function validPreview(value: unknown): value is Preview {
  return (
    record(value) &&
    list(value.visible, visible) &&
    list(value.answers, answer) &&
    list(
      value.issues,
      (x) =>
        record(x) &&
        text(x.kind) &&
        optional(x.code) &&
        (x.occurrence === null || Number.isSafeInteger(x.occurrence)),
    )
  )
}
export function validCatalogue(value: unknown, product: string): value is Catalogue {
  if (!record(value)) return false
  const ids = new Set<unknown>()
  const sets = new Map<unknown, unknown>()
  return (
    list(value.questionnaires, (x) => {
      if (
        !record(x) ||
        !stamp(x) ||
        x.productVersionId !== product ||
        !list(x.fields, field) ||
        ids.has(x.questionnaireVersionId)
      )
        return false
      ids.add(x.questionnaireVersionId)
      return true
    }) &&
    list(value.rules, (x) => {
      if (
        !record(x) ||
        !stamp(x) ||
        !ids.has(x.questionnaireVersionId) ||
        !text(x.ruleVersionId) ||
        !list(x.rules, rule) ||
        sets.has(x.ruleVersionId)
      )
        return false
      sets.set(x.ruleVersionId, x.questionnaireVersionId)
      return true
    }) &&
    list(
      value.simulations,
      (x) =>
        record(x) &&
        stamp(x) &&
        x.productVersionId === product &&
        text(x.simulationId) &&
        text(x.ruleVersionId) &&
        sets.get(x.ruleVersionId) === x.questionnaireVersionId &&
        text(x.scenario) &&
        contains(outcomes, x.outcome) &&
        list(x.answers, answer) &&
        list(x.matchedRuleCodes, text),
    )
  )
}
