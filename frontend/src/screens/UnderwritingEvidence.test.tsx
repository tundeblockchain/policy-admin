import { screen } from '@testing-library/react'
import { it, expect, vi, afterEach } from 'vitest'
import { work, offered, path, setup } from '../test/underwritingFixture'
import { EvidenceCategory } from '../api/underwriting'
import { ConfigurationFailure } from '../api/configurationRequest'
import { fileError } from '../api/evidenceFiles'

const evidence = [
  {
    revision: 1,
    life: 1,
    category: EvidenceCategory.Identity,
    dueDate: '2031-01-01',
    reason: 'Synthetic document',
    needsReview: false,
    reminders: 0,
  },
]
const attachment = { revision: 2, relatedRevision: 1, fileName: 'identity.pdf', mediaType: 'application/pdf' }
const attached = { ...work, revision: 2, evidence, attachments: [attachment] }
const file = new File(['demo'], attachment.fileName, { type: attachment.mediaType })
afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

it(
  'encodes evidence only on confirmation and downloads a verified attachment',
  { timeout: 20000 },
  async () => {
    const { click, user, request } = setup({ ...work, evidence })
    await click('Attach evidence')
    await user.upload(screen.getByLabelText(/Evidence file/), file)
    expect(screen.getByRole('button', { name: 'Confirm attach evidence' })).toBeEnabled()
    expect(request).toHaveBeenCalledTimes(1)
    request.mockResolvedValueOnce(attached)
    await click('Confirm attach evidence')
    expect(await screen.findByText('Download identity.pdf')).toBeVisible()
    expect(request).toHaveBeenLastCalledWith(
      path + 'attach',
      expect.any(AbortSignal),
      JSON.stringify({
        relatedRevision: 1,
        content: 'ZGVtbw==',
        fileName: file.name,
        mediaType: file.type,
        revision: 1,
        applicationRevision: 2,
      }),
    )
    const open = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    const revoke = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined)
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:synthetic')
    request.mockResolvedValueOnce(file)
    await click('Download identity.pdf')
    expect(request).toHaveBeenLastCalledWith(
      path + 'download',
      expect.any(AbortSignal),
      JSON.stringify({ revision: 2, applicationRevision: 2, relatedRevision: attachment.revision }),
      'evidence',
    )
    expect(open).toHaveBeenCalledOnce()
    expect(revoke).toHaveBeenCalledWith('blob:synthetic')
  },
)
it('rejects invalid types, names and files over the server limit', () => {
  expect(fileError(file, file.size)).toBeUndefined()
  expect(fileError(file, file.size - 1)).toBeTruthy()
  for (const name of ['.document.pdf', '../file.pdf', 'file.png', 'name.pdf.exe', 'path:demo.pdf']) {
    expect(fileError(new File(['demo'], name, { type: file.type }), work.maximumBytes)).toBeTruthy()
  }
})
it('hides attachments on a stale or revoked download', async () => {
  const { request, click } = setup(attached)
  request.mockRejectedValueOnce(new ConfigurationFailure(403, 'Access denied.'))
  await click('Download identity.pdf')
  expect(await screen.findByRole('alert')).toBeVisible()
  expect(screen.queryByText(/identity.pdf/)).toBeNull()
})
it('strips restricted attachments from scoped offer responses', async () => {
  setup({ ...offered, attachments: [attachment] }, false)
  expect(await screen.findByText('Record acceptance')).toBeVisible()
  expect(screen.queryByText(/identity.pdf/)).toBeNull()
})
