import type { Questionnaire, RuleSet } from '../api/questionnaires'

const hex = 16
const alphaNumeric = 36

// Display only. Selections and approval commands always use the complete stored ID.
export function reference(kind: 'PRD' | 'QST' | 'RUL' | 'SIM' | 'FRM' | 'CMP' | 'RAT', id: string) {
  const match = /^([a-f\d]{8})-([a-f\d]{4})-[a-f\d]{4}-[a-f\d]{4}-[a-f\d]{12}$/i.exec(id)
  if (!match) return id
  const value = Number.parseInt(match[1] + match[2], hex)
  return kind + '-' + value.toString(alphaNumeric).toUpperCase()
}

export function questionnaireOption(q: Questionnaire) {
  return {
    value: q.questionnaireVersionId,
    label: (q.fields[0]?.label ?? '') + ' · ' + reference('QST', q.questionnaireVersionId),
  }
}

export function ruleOption(r: RuleSet) {
  return { value: r.ruleVersionId, label: reference('RUL', r.ruleVersionId) }
}
