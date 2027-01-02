import { ConfigurationFailure } from '../api/configurationRequest'
import { useCallback, useState } from 'react'

import { DisclosureOperation as Operation, type DisclosureInput } from '../api/disclosures'
import type { DisclosureClient } from '../api/disclosureClient'
import type { ApplicationSummary } from '../api/applicationClient'
import type { Visible } from '../api/questionnaires'

import { sameField, changeAnswer, previewInput } from './disclosureForm'
import { useConfiguration } from './useConfiguration'

export type Props = { client: DisclosureClient; summary: ApplicationSummary; lock: (value: boolean) => void }
export function useDisclosures({ client, summary, lock }: Props) {
  const load = useCallback(
    (signal: AbortSignal) => client(summary, Operation.Fetch, signal),
    [client, summary],
  )
  const { mount, retry, data, setData, failure, setFailure, reload, run, busy } = useConfiguration(load)
  const [draft, edit] = useState<DisclosureInput>()
  const [needsCheck, check] = useState(false)
  const [notice, notify] = useState('')
  const current = data?.lives.find((life) => life.life === draft?.life)

  function begin(next?: DisclosureInput) {
    edit(next)
    lock(!!next)
    setFailure(undefined)
    notify('')
    // Masked lives have no saved validation state. Validate new input before confirming.
    check(!!next && !data?.canViewAnswers)
  }
  function perform(operation: Operation, input?: DisclosureInput) {
    if (!data) return
    notify('')
    void run(
      async (signal) => {
        try {
          const body = operation === Operation.Preview && input ? previewInput(data.fields, input) : input
          const result = await client(summary, operation, signal, data.revision, body)
          // A revoked medical grant invalidates both the loaded snapshot and any edits based on it.
          if (data.canViewAnswers && !result.canViewAnswers)
            throw new ConfigurationFailure(403, 'Access has changed. Reload disclosures to continue.')
          return result
        } catch (error) {
          if (
            !signal.aborted &&
            error instanceof ConfigurationFailure &&
            [401, 403, 404].includes(error.status)
          ) {
            begin()
            setData(undefined)
          }
          throw error
        }
      },
      (next) => {
        if (next.readOnly) {
          begin()
          setData(next)
          return
        }
        if (operation === Operation.Preview && input) {
          const result = next.lives.find((item) => item.life === input.life)
          if (!result) return
          // Retain the current operator's unsaved input only. Never hydrate broker answers from preview.
          // An expansion failure returns no controls. Keep the count editable for recovery.
          const visible = result.visible.length ? result.visible : (current?.visible ?? [])
          edit({ ...input, answers: input.answers.filter((a) => visible.some((key) => sameField(key, a))) })
          setData({
            ...data,
            lives: data.lives.map((l) =>
              l.life === input.life ? { ...l, visible, issues: result.issues } : l,
            ),
          })
          check(false)
          return
        }
        setData(next)
        begin()
        notify(operation === Operation.Submit ? 'Application submitted.' : 'Disclosures saved.')
      },
    )
  }
  function change(key: Visible, values: string[], immediate: boolean) {
    if (!data || !draft) return
    const next = changeAnswer(draft, key, values)
    edit(next)
    check(true)
    if (immediate) perform(Operation.Preview, next)
  }
  return {
    mount,
    retry,
    data,
    failure,
    reload,
    busy,
    draft,
    edit,
    current,
    notice,
    needsCheck,
    change,
    begin,
    perform,
  }
}
