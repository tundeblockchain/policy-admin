# Frontend design

## Source folders

Keep main.tsx as the browser entry point. Put each responsibility under frontend/src and keep tests beside their implementation.

| Folder | Responsibility |
| --- | --- |
| app | Application startup, providers, routing and session transitions |
| layouts | Shared page structure and navigation |
| screens | Page content and workflow coordination, including loading and error states |
| components | Reusable UI and focused controls such as the role editor and wordmark |
| api | HTTP clients, response validation and transport types |
| state | Session contracts and stores independent of React screens |
| styles | Branding and Material UI theme configuration |
| utils | Small shared helpers such as heading focus |
| test | Shared test setup |

Keep files under 150 lines. Extract focused components before a screen grows too large. Pass clients into screens and keep HTTP calls in api. State and API modules must not import views.

Build the staff and broker application in React, TypeScript, Vite and Material UI. Sprint 1 demonstrates sign-in, a permission-aware dashboard, a read-only account view and sign-out. Later milestones add the [business workflows](../requirements/README.md). Keep unfinished routes out of navigation.

## Screen structure

| Route | Layout and behaviour |
| --- | --- |
| `/login` | Single column with visible labels, one primary sign-in action and a concise error area. Disable repeated submission while Firebase authenticates. |
| `/dashboard` | Show the signed-in name, assigned roles, operating scope and a summary of permitted capabilities from the API. Group capabilities by business area and omit empty groups. Provide a link to account details. |
| `/account` | Show identity, assigned roles and brokerage scope where supplied. Provide a return link and a sign-out action. Role editing belongs to administration in a later milestone. |
| Unknown route | Show a safe route back to the dashboard or sign-in without exposing record details. |

Use a persistent header with the product name and account menu. Include a skip link, a labelled navigation landmark, one main heading per page and a visible current page indicator. Move focus to the heading on route changes. On wide screens use a 240 px left navigation panel and a two-column dashboard. Below 900 px use a single column and a dismissible drawer. Escape closes it and focus returns to the trigger.

Future navigation groups cover customers, new business, underwriting, policies, finance, claims, documents, reporting and administration. Record pages share a reference, status, contextual actions and permission-filtered tabs. Keep filters on return from a detail page. Distinguish no matching records from a failed load.

## Theme and components

- Keep the approved Policy Admin Cobalt layout and spacing. Use configurable branding, a dark navy sidebar (#0C1C38), cobalt actions (#2157D5), navy text (#142849), white surfaces and a light workspace (#F4F7FC). Use Inter with system fallbacks, 16 px body, 24 px page headings, an 8 px spacing scale and 44 px minimum touch targets.
- Keep the sign-in form in one column beside the branded illustration on desktop. Collapse the illustration to a compact brand header on mobile. Preserve the approved Customer and Policy 360° layout for later milestones with a record heading, summary strip, tabs and two-column details.
- Show status as text with an optional icon. Keep keyboard focus visible and pair each invalid field with its error. Announce loading and failure states without moving focus on background refresh.
- Reuse a page heading, navigation item, status label, form field and loading, empty and retry panels. Give controls accessible names and typed props. Format GBP using en-GB and show unambiguous dates such as 15 June 2030.

## Identity and permission boundary

Wait for Firebase session restoration before rendering protected content. Use the Firebase client to obtain a bearer token for the typed API client. Call `GET /api/me` for `displayName` (string), `roles` and `permissions` (string arrays), and `brokerageId` (string or null). Treat a missing permission as unavailable. A null brokerage ID never grants a permission. The API enforces permissions and record scope on every request.

| Condition | Visible outcome |
| --- | --- |
| Signed out | Redirect protected routes to sign-in. |
| Loading identity | Show progress without briefly displaying a previous user's dashboard. |
| Signed in with no business permissions | Show an empty access summary and offer account details and sign-out. |
| Expired token or 401 | Refresh once and retry the identity read. On a second 401, clear the session view and require sign-in. |
| 403 | Show access denied with sign-out available. Do not retry automatically. |
| Offline or server error | Offer manual retry without showing stale permissions or treating a failed response as an empty result. |
| Sign-out or identity switch | Cancel outstanding reads, discard late responses and clear scoped state. Back navigation must not restore protected content. |

## Sprint 1 demonstration and checks

1. In Playwright, open a protected URL signed out, sign in with a synthetic staff identity, navigate from dashboard to account and back, reload and sign out. Check browser Back after sign-out.
2. Repeat with a synthetic broker whose permissions differ. Confirm only that identity's capabilities and brokerage appear. Use fixture permissions agreed with the API team. A separate API test must prove denial outside the assigned scope.
3. In Vitest, cover rapid repeated sign-in, focus on validation failure, empty permissions, 401 retry limits, 403, offline recovery and a delayed staff response arriving after switching to the broker.
4. Check keyboard-only operation at 360 px and 1280 px widths. Confirm no horizontal page scrolling, drawer focus recovery and readable status text at 200% zoom.

Use email and password with the local Firebase emulator and the [demo identities](../engineering/local.md). Product decisions about within-brokerage visibility and default permission grants remain open.
