import { Questionnaires } from '../screens/Questionnaires'
import { ListChecks } from 'lucide-react'
import { RateImports } from '../screens/RateImports'
import { PremiumFormulas } from '../screens/PremiumFormulas'
import { Calculator } from 'lucide-react'
import { TableProperties } from 'lucide-react'
import { Layers, FileText } from 'lucide-react'
import { Quotations } from '../screens/Quotations'
import { UnderwritingQueue } from '../screens/UnderwritingQueue'
import { ClipboardCheck } from 'lucide-react'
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
  const canFetch = session.permissions.includes('approvals.fetch')
  const canSubmit = session.permissions.includes('approvals.submit')
  const publications = canFetch && canSubmit ? session.publications : undefined
  const queue = session.applications?.underwriting?.queue
  return [
    configuration(
      '/quotes',
      'Quotations',
      FileText,
      !session.roles.some((role) => role.trim().toLowerCase() === 'broker read-only') &&
        session.permissions.includes('quotes.calculate') &&
        session.quotes && (
          <Quotations
            client={session.quotes}
            applications={
              session.permissions.includes('applications.manage') ? session.applications : undefined
            }
            customers={session.permissions.includes('customers.fetch') ? session.customers : undefined}
            breakdown={session.permissions.includes('quotes.breakdown')}
          />
        ),
    ),
    configuration(
      '/underwriting',
      'Underwriting',
      ClipboardCheck,
      internal &&
        queue &&
        [
          'applications.manage',
          'underwriting.manage',
          'medical.fetch',
          'quotes.calculate',
          'customers.fetch',
        ].every((p) => session.permissions.includes(p)) &&
        !session.roles.some((role) => role.trim().toLowerCase() === 'broker read-only') && (
          <UnderwritingQueue client={queue} />
        ),
    ),
    configuration(
      '/questionnaires',
      'Questionnaires',
      ListChecks,
      internal && session.permissions.includes('products.manage') && session.questionnaires && (
        <Questionnaires
          client={session.questionnaires}
          approvals={canFetch ? session.questionnairePublications : undefined}
          canSubmit={canSubmit}
        />
      ),
    ),
    configuration(
      '/rates',
      'Rate imports',
      TableProperties,
      internal && session.permissions.includes('rates.manage') && session.rates && (
        <RateImports client={session.rates} publications={publications} />
      ),
    ),
    configuration(
      '/formulas',
      'Premium formulas',
      Calculator,
      internal && session.permissions.includes('rates.manage') && session.formulas && (
        <PremiumFormulas
          client={session.formulas}
          approvals={canFetch ? session.formulaPublications : undefined}
          canSubmit={canSubmit}
        />
      ),
    ),
    configuration(
      '/products',
      'Product versions',
      Layers,
      internal && session.permissions.includes('products.manage') && session.products && (
        <ProductVersions client={session.products} publications={publications} />
      ),
    ),
  ]
}
