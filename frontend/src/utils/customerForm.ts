import type { Details, Move } from '../api/customer'

function read(form: FormData) {
  return (key: string) => {
    const value = form.get(key)
    return typeof value === 'string' ? value.trim() : ''
  }
}
export function readDetails(form: FormData): Details {
  const text = read(form)
  const preference = (key: string) => (text(key) ? text(key) === 'yes' : null)
  return {
    personal: {
      title: text('title'),
      givenNames: text('givenNames'),
      surname: text('surname'),
      dateOfBirth: text('dateOfBirth'),
      nationality: text('nationality'),
      countryOfBirth: text('countryOfBirth'),
      countryOfResidence: text('countryOfResidence'),
    },
    employment: {
      occupation: text('occupation') || null,
      status: text('status'),
      employer: text('employer') || null,
    },
    contact: {
      email: text('email') || null,
      mobile: text('mobile') || null,
      telephone: text('telephone') || null,
      preferredMethod: text('preferredMethod') || null,
      marketingEmail: preference('marketingEmail'),
      marketingSms: preference('marketingSms'),
      marketingPhone: preference('marketingPhone'),
      marketingPost: preference('marketingPost'),
    },
  }
}
export function readMove(form: FormData): Move {
  const text = read(form)
  return {
    address: {
      line1: text('line1'),
      line2: text('line2') || null,
      town: text('town'),
      county: text('county') || null,
      postcode: text('postcode'),
      country: text('country'),
    },
    effectiveFrom: text('effectiveFrom'),
  }
}
