import { expect } from '@playwright/test';
import { Given, Then, When } from './fixtures';

const LESSON = 'Üben';

const SOLUTIONS: Record<string, string[]> = {
  'Ich will Tee.': ['Ik wil thee.'],
};

Given('der Satz {string} wurde noch nie geübt', async ({ api }, source: string) => {
  await api.importLesson(LESSON, { [source]: SOLUTIONS[source] });
});

When('ich ihn übe', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: LESSON }).click();
});

Then('beantworte ich ihn mit Kacheln', async ({ page }) => {
  await expect(page.locator('.pool')).toBeVisible();
  await expect(page.getByLabel('Auf Niederländisch')).toHaveCount(0);
});
