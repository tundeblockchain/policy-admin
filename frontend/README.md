# Policy Admin frontend

Run these commands in the frontend directory with Node.js 24 and npm 11. The explicit prefix keeps dependencies local to this package.

```sh
npm --prefix . ci
npm --prefix . run build
npm --prefix . test
npm --prefix . run dev
```

Start the [local services](../docs/engineering/local.md), apply the database fixtures and run the API on 127.0.0.1 port 5080. In the local Vite development server, sign in with staff@example.test or broker@example.test using the local demo password. Use unmapped@example.test to check access denial. Never enter real credentials.

The Firebase Auth emulator runs on 127.0.0.1 port 9099. The client uses browser session persistence and the Vite server proxies GET /api/me to the [API](../docs/architecture/services.md). Only the API decides permissions. Hosted builds and non-loopback hosts leave sign-in unavailable pending deployment configuration. Use npm run check for formatting, lint, tests and a production build.
