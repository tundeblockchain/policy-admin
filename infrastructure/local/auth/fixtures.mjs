import { spawn } from 'node:child_process';
import { createServer } from 'node:net';
import { setTimeout as delay } from 'node:timers/promises';
import { initializeApp } from 'firebase-admin/app';
import { getAuth } from 'firebase-admin/auth';

const projectId = 'demo-policy-admin';
const password = process.env.PAS_DEMO_PASSWORD;
if (process.env.FIREBASE_AUTH_EMULATOR_HOST !== '127.0.0.1:9099' || !password || password.length < 8) {
  throw new Error('Local Auth emulator and a demo password of at least 8 characters required');
}
const auth = getAuth(initializeApp({ projectId }));
const fixtures = [
  ['pas-admin', 'admin@example.test', 'Jamie Quinn'],
  ['pas-broker-b', 'broker-b@example.test', 'Robin Ellis'],
  ['pas-staff', 'staff@example.test', 'Sam Taylor'],
  ['pas-broker', 'broker@example.test', 'Alex Morgan'],
  ['pas-unmapped', 'unmapped@example.test', 'Casey Reed'],
];

async function verifyOrSeed(seed) {
  for (const [uid, email, displayName] of fixtures) {
    try {
      const existing = await auth.getUser(uid);
      if (existing.email !== email || existing.disabled) throw new Error('Unexpected demo identity');
    } catch (error) {
      if (!seed || error.code !== 'auth/user-not-found') throw error;
      await auth.createUser({ uid, email, password, displayName });
    }
  }
}

if (process.argv[2] === 'smoke') {
  await verifyOrSeed(false);
  for (const [uid, email] of fixtures) {
    const response = await fetch('http://127.0.0.1:9099/identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key=demo', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password, returnSecureToken: true }),
      signal: AbortSignal.timeout(5000),
    });
    const result = await response.json();
    if (!response.ok || result.localId !== uid || !result.idToken) {
      throw new Error('Unexpected sign-in result for ' + uid);
    }
    console.log('Sign-in passed for ' + uid);
  }
} else if (process.argv[2] === 'check') {
  await verifyOrSeed(false);
} else if (process.argv[2] === 'start') {
  // Never seed an emulator already listening on the local demo port.
  await new Promise((resolve, reject) => {
    const probe = createServer();
    probe.once('error', reject);
    probe.listen(9099, '127.0.0.1', () => probe.close(resolve));
  });
  const cli = spawn(process.execPath, [
    './node_modules/firebase-tools/lib/bin/firebase.js',
    'emulators:start', '--only', 'auth', '--project', projectId,
  ], { stdio: 'inherit' });
  for (const signal of ['SIGINT', 'SIGTERM']) process.once(signal, () => cli.kill(signal));
  cli.once('exit', code => process.exit(code ?? 1));
  try {
    for (let attempt = 0; attempt < 60; attempt++) {
      const response = await fetch('http://127.0.0.1:9099/', { signal: AbortSignal.timeout(1000) })
        .catch(() => null);
      if (response) break;
      await delay(1000);
    }
    await verifyOrSeed(true);
    console.log('Synthetic Auth identities ready');
  } catch (error) {
    console.error('Demo setup failed', error.code ?? error.name);
    cli.kill('SIGTERM');
    process.exit(1);
  }
} else {
  throw new Error('Expected start, check or smoke');
}
