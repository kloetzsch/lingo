import { expect, test } from '@playwright/test';

test('Swagger-Oberfläche zeigt und ruft die API', async ({ page }) => {
  await page.goto('/api/docs');
  await expect(page.locator('[data-path="/api/units"]')).toBeVisible();

  await page.locator('[data-path="/api/lessons"]').click();
  await page.getByRole('button', { name: 'Try it out' }).click();
  const answer = page.waitForResponse((response) => response.url().endsWith('/api/lessons'));
  await page.getByRole('button', { name: 'Execute' }).click();
  expect((await answer).status()).toBe(200);
});
