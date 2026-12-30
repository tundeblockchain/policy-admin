import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  // Cache the React runtime independently of changing application screens.
  build: {
    rollupOptions: {
      output: { manualChunks: { react: ['react', 'react-dom/client', 'react/jsx-runtime'] } },
    },
  },
  server: { proxy: { '/api/': 'http://127.0.0.1:5080' } },
  test: { environment: 'jsdom', setupFiles: ['./src/test/testSetup.ts'] },
})
