import type { QuestionnairePublication } from '../api/publications'

const stamp = { questionnaireVersionId: 'questions', changedBy: 'editor', dateModified: '2030-02-01' }
const questionnaire = {
  ...stamp,
  productVersionId: 'product',
  fields: [
    {
      code: 'travel',
      position: 1,
      label: 'Travel planned',
      kind: 'YesNo',
      required: true,
      options: [],
      parentCode: null,
      visibleWhenCode: null,
      visibleWhenValue: null,
    },
    {
      code: 'place',
      position: 2,
      label: 'Destination',
      kind: 'Text',
      required: true,
      options: [],
      parentCode: null,
      visibleWhenCode: 'travel',
      visibleWhenValue: 'Yes',
    },
  ],
} satisfies QuestionnairePublication['questionnaire']
const ruleVersion = {
  ...stamp,
  ruleVersionId: 'rules',
  rules: [
    {
      position: 1,
      code: 'travel-review',
      fieldCode: 'travel',
      operator: 'Equal',
      operand: 'Yes',
      outcome: 'Refer',
      reason: 'Check travel',
    },
  ],
} satisfies QuestionnairePublication['ruleVersion']
export const pending = {
  questionnaire,
  ruleVersion,
  id: 'attempt',
  maker: 'maker',
  checker: null,
  reason: null,
  status: 'Pending',
  revision: 1,
  canApprove: true,
  canReject: true,
  canRefer: true,
  canWithdraw: false,
  canResubmit: false,
}
