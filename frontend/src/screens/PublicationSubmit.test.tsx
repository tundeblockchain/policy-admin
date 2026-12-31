import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { it, expect, vi } from 'vitest'
import { App } from '../app/App'
import { defaults, version } from '../test/productFixture'
import { rate } from '../test/publicationFixture'

function setup(path: string, canSubmit = true) {
  const submit = vi.fn().mockResolvedValue(undefined)
  const permissions = ['products.manage', 'rates.manage', 'approvals.fetch']
  if (canSubmit) permissions.push('approvals.submit')
  render(
    <MemoryRouter initialEntries={[path]}>
      <App
        session={{
          status: 'ready',
          displayName: 'Synthetic',
          permissions,
          roles: [],
          brokerageId: null,
          signOut: vi.fn(),
          products: {
            fetchCatalog: vi.fn().mockResolvedValue({ defaults, versions: [version] }),
            saveDraft: vi.fn(),
          },
          rates: {
            fetchRates: vi.fn().mockResolvedValue({ versions: [version], rates: [rate] }),
            importRates: vi.fn(),
          },
          publications: { submit, list: vi.fn(), decide: vi.fn() },
        }}
      />
    </MemoryRouter>,
  )
  return { submit, user: userEvent.setup() }
}
it.each([
  ['/products', 'Product', version.productVersionId],
  ['/rates', 'Rate', rate.rateVersionId],
])('submits an immutable draft on %s', async (path, kind, versionId) => {
  const { user, submit } = setup(path)
  await user.click(await screen.findByRole('button', { name: 'Submit for approval' }))
  expect(submit).toHaveBeenCalledWith({ kind, versionId }, expect.any(AbortSignal))
  expect(await screen.findByRole('link', { name: 'View publications' })).toHaveAttribute(
    'href',
    '/approvals?queue=publications',
  )
  expect(screen.queryByRole('button', { name: 'Submit for approval' })).toBeNull()
})
it('hides publication submission from managers with no submission permission', async () => {
  setup('/products', false)
  expect(await screen.findByText('Draft')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Submit for approval' })).toBeNull()
})
