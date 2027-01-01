export const kinds = [
  'YesNo',
  'SingleChoice',
  'MultipleChoice',
  'Text',
  'Number',
  'Currency',
  'Date',
  'Attachment',
  'RepeatableGroup',
] as const
export const operators = [
  'Equal',
  'LessThan',
  'LessThanOrEqual',
  'GreaterThan',
  'GreaterThanOrEqual',
] as const
// Existing published rules use these wire names, including historical simulations.
export const outcomeLabels = {
  Accept: 'Accept',
  Rated: 'Rated',
  Excluded: 'Excluded',
  EvidenceRequired: 'Evidence required',
  Refer: 'Refer',
  Postponed: 'Postponed',
  Decline: 'Decline',
} as const
export const outcomes = Object.keys(outcomeLabels).filter(
  (name): name is keyof typeof outcomeLabels => Object.hasOwn(outcomeLabels, name),
)
export type Field = {
  code: string
  label: string
  position: number
  kind: (typeof kinds)[number]
  options: string[]
  required: boolean
  parentCode: string | null
  visibleWhenCode: string | null
  visibleWhenValue: string | null
}
export type Rule = {
  code: string
  position: number
  fieldCode: string
  operator: (typeof operators)[number]
  operand: string
  outcome: (typeof outcomes)[number]
  reason: string
}
export type Visible = { fieldCode: string; occurrence: number }
export type Answer = Visible & { values: string[] }
export type Preview = {
  visible: Visible[]
  answers: Answer[]
  issues: { kind: string; code: string | null; occurrence: number | null }[]
}
type Stamp = { changedBy: string; dateModified: string }
export type Questionnaire = Stamp & {
  productVersionId: string
  questionnaireVersionId: string
  fields: Field[]
}
export type RuleSet = Stamp & { ruleVersionId: string; questionnaireVersionId: string; rules: Rule[] }
export type Trial = {
  questionnaireVersionId: string
  ruleVersionId: string
  scenario: string
  answers: Answer[]
}
export type Simulation = Stamp &
  Trial & {
    productVersionId: string
    simulationId: string
    outcome: Rule['outcome']
    matchedRuleCodes: string[]
  }
export type Catalogue = { questionnaires: Questionnaire[]; rules: RuleSet[]; simulations: Simulation[] }
export type Save =
  | { section: ''; body: { fields: Field[] } }
  | { section: '/rules'; body: { questionnaireVersionId: string; rules: Rule[] } }
  | { section: '/simulations'; body: Trial }
