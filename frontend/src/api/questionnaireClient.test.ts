import { it, expect, vi } from 'vitest'
import { questionnaireClient } from './questionnaireClient'
const signal = new AbortController().signal
it('validates scoped version links before returning a catalogue', async () => {
  const request = vi.fn().mockResolvedValue({
    questionnaires: [],
    rules: [{ questionnaireVersionId: 'missing', rules: [] }],
    simulations: [],
  })
  await expect(questionnaireClient(request).fetchCatalogue('a/b', signal)).rejects.toThrow()
  expect(request).toHaveBeenCalledWith('questionnaires/a%2Fb', signal, undefined)
})
it('rejects malformed previews and sends answer values without converting decimals', async () => {
  const request = vi.fn().mockResolvedValue({ visible: [], answers: [], issues: [null] })
  const answers = [{ fieldCode: 'payment', occurrence: 0, values: ['1.10'] }]
  await expect(questionnaireClient(request).preview('id', 'q', answers, signal)).rejects.toThrow()
  expect(request).toHaveBeenCalledWith(
    'questionnaires/id/preview',
    signal,
    JSON.stringify({ questionnaireVersionId: 'q', answers }),
  )
})
