# Policy Admin frontend

Run these commands in the frontend directory with Node.js 24 and npm 11. The explicit prefix keeps dependencies local to this package.

```sh
npm --prefix . ci
npm --prefix . run build
npm --prefix . test
npm --prefix . run dev
```

PAS-17 provides the Cobalt login, protected workspace and access states. The preview starts signed out with credential entry disabled. PAS-18 will supply the authenticated session to App. This avoids collecting credentials or exposing a local authentication bypass. The API remains responsible for authorisation.

The [frontend design](../docs/architecture/frontend.md) and [API contract](../docs/architecture/services.md) describe intended integration. Vitest supplies synthetic sessions directly to the component. Browser integration, emulator authentication and API permission tests follow with PAS-18 through PAS-20.
