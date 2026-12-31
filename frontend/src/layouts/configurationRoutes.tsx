import { Layers } from 'lucide-react'
import type { Session } from '../state/session'
import { ProductVersions } from '../screens/ProductVersions'
import type { ReactNode } from 'react'
function configuration(path: string, label: string, icon: typeof Layers, screen: ReactNode) {
  return {
    path,
    title: screen ? label : 'Access denied',
    link: screen ? ([path, label, icon] as const) : null,
    screen: screen || <p>Contact your administrator to request access.</p>,
  }
}
export function configurationRoutes(session: Extract<Session, { status: 'ready' }>) {
  const internal = session.brokerageId === null
  return [
    configuration(
      '/products',
      'Product versions',
      Layers,
      internal && session.permissions.includes('products.manage') && session.products && (
        <ProductVersions client={session.products} />
      ),
    ),
  ]
}
