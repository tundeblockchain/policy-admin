import process from 'node:process'
import { build, createLogger } from 'vite'
const logger = createLogger()
process.on('warning', () => {
  process.exitCode = 1
})
await build({ customLogger: logger })
if (logger.hasWarned) throw new Error('Vite reported build warnings')
