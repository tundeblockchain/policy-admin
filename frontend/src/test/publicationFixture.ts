import type { Publication } from '../api/publications'
import { version } from './productFixture'

export const pending: Publication = {
  id: '295e250b-948c-4eb3-bad1-6e8318394ac6',
  kind: 'Product',
  versionId: version.productVersionId,
  productVersionId: version.productVersionId,
  effectiveFrom: version.effectiveFrom,
  effectiveTo: null,
  status: 'Pending',
  maker: 'Synthetic maker',
  checker: null,
  revision: 1,
  reason: null,
  product: { ...version, status: 'Pending' },
  rate: null,
  canApprove: true,
  canReject: true,
  canRefer: true,
  canWithdraw: false,
  canResubmit: false,
}
export const rate = {
  rateVersionId: '8cfa4ceb-a37c-4e1a-a692-a49a91106b91',
  productVersionId: version.productVersionId,
  effectiveFrom: version.effectiveFrom,
  effectiveTo: null,
  rowCount: 5,
  status: 'Draft',
}
