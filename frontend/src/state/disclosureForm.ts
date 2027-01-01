import type { Answer, Field, Visible } from '../api/questionnaires'
import type { DisclosureInput, DisclosureLife } from '../api/disclosures'

export function sameField(a: Visible, b: Visible) {
  return a.fieldCode === b.fieldCode && a.occurrence === b.occurrence
}

export function startDisclosure(life: DisclosureLife): DisclosureInput {
  // Every amendment needs fresh confirmation, even if the prior submission was complete.
  return { life: life.life, answers: life.answers, declared: false, consented: false }
}

export function changeAnswer(draft: DisclosureInput, key: Visible, values: string[]) {
  const answers: Answer[] = draft.answers.filter((answer) => !sameField(key, answer))
  if (values.length) answers.push({ fieldCode: key.fieldCode, occurrence: key.occurrence, values })
  return { life: draft.life, answers, declared: false, consented: false }
}

export function previewInput(fields: Field[], draft: DisclosureInput) {
  // Wait until preview so clearing and retyping a group count doesn't erase every child.
  const answers = draft.answers
  const parents = new Map(fields.map((field) => [field.code, field.parentCode]))
  const counts = new Map(answers.map((answer) => [answer.fieldCode, answer.values[0]]))
  // Drop removed repeat groups before preview. Remaining visibility comes from the server.
  const retained = answers.filter((answer) => {
    const parent = parents.get(answer.fieldCode)
    if (!parent) return true
    const count = counts.get(parent) ?? '0'
    return /^\d+$/.test(count) && answer.occurrence <= Number(count)
  })
  return { ...draft, answers: retained }
}
