import { defineConfig } from '@playwright/test';
import { defineBddProject } from 'playwright-bdd';

export default defineConfig({
  projects: [
    // Die Szenarien aus /spec mit @browser; bddgen erzeugt daraus die Tests.
    defineBddProject({ name: 'spec', featuresRoot: '../spec', steps: 'steps/*.ts', tags: '@browser' }),
    { name: 'tests', testDir: 'tests' },
  ],
  workers: 1,
  retries: 0,
  forbidOnly: !!process.env['CI'],
  reporter: [
    ['list'],
    ['html', { open: 'never' }],
    // Zeigt Fehler in GitHub direkt am Lauf, ohne dass man das Log öffnen muss.
    ...(process.env['CI'] ? [['github'] as const] : []),
  ],
  use: {
    baseURL: 'http://localhost',
    locale: 'de-DE',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },
});
