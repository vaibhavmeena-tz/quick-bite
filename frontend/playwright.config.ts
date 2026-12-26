import { defineConfig } from '@playwright/test'

/**
 * Clicks through the real app in a real browser, against the real API.
 * Start the API first; the web app is started here if it is not running yet.
 * Uses the Edge that comes with Windows. Elsewhere: E2E_BROWSER=chrome npm run e2e
 */
export default defineConfig({
  testDir: 'e2e',
  fullyParallel: true,
  use: {
    baseURL: 'http://localhost:5173',
    channel: process.env.E2E_BROWSER ?? 'msedge',
    screenshot: 'only-on-failure',
  },
  webServer: { command: 'npm run dev', url: 'http://localhost:5173', reuseExistingServer: true },
})
