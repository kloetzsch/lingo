import { expect, Page, test } from '@playwright/test';

/** Die Oberfläche zeigt nicht jeden Fehler, deshalb zählen auch die Antworten der API. */
function collectApiErrors(page: Page): string[] {
  const errors: string[] = [];
  page.on('response', (response) => {
    if (response.url().includes('/api/') && response.status() >= 400) {
      errors.push(`${response.status()} ${response.request().method()} ${response.url()}`);
    }
  });
  page.on('requestfailed', (request) => {
    // Beim Seitenwechsel bricht der Browser laufende Anfragen ab, das ist kein Fehler.
    if (request.failure()?.errorText !== 'net::ERR_ABORTED') {
      errors.push(`${request.failure()?.errorText} ${request.url()}`);
    }
  });
  page.on('pageerror', (error) => errors.push(error.message));
  return errors;
}

/**
 * Was die Szenarien aus /spec nicht prüfen, weil es dort nicht beschrieben ist. Alles andere rund um
 * Lektionen und Üben prüfen die Schritte in ../steps.
 */
test('Noch nicht beschrieben: Kacheln per Knopf prüfen, Anzeige nach Rückgängig und Löschen', async ({
  page,
  request,
}) => {
  const errors = collectApiErrors(page);
  const button = (name: string) => page.getByRole('button', { name, exact: true });
  const json = JSON.stringify({
    title: 'Gesamttest',
    sentences: [{ de: 'Ich will Tee.', nl: ['Ik wil thee.'] }],
  });
  await expect(await request.post('/api/lessons/import', { data: { json } })).toBeOK();

  await test.step('mit Kacheln über „Prüfen“ antworten', async () => {
    await page.goto('/');
    await page.getByRole('link', { name: 'Gesamttest' }).click();
    for (const word of ['ik', 'wil', 'thee']) {
      await page.locator('.pool').getByRole('button', { name: word, exact: true }).click();
    }
    await button('Prüfen').click();
    await expect(page.getByText('✓ Richtig')).toBeVisible();
  });

  await test.step('Rückgängig zeigt wieder das falsche Ergebnis', async () => {
    await page.reload();
    await page.getByLabel('Auf Niederländisch').fill('Iets heel anders');
    await button('Prüfen').click();
    await button('Meine Antwort war auch richtig').click();
    await expect(page.getByText('✓ Als richtig gespeichert')).toBeVisible();
    await button('Rückgängig').click();
    await expect(page.getByText('✗ Noch nicht richtig')).toBeVisible();
  });

  await test.step('Löschen aktualisiert die Verwaltung', async () => {
    page.on('dialog', (dialog) => dialog.accept());
    await page.goto('/verwaltung');
    await page.getByRole('button', { name: /^Gesamttest/ }).click();
    await button('Satz „Ich will Tee.“ löschen').click();
    await expect(page.getByText('0 Sätze · 0 fällig')).toBeVisible();
    await button('Lektion „Gesamttest“ löschen').click();
    await expect(page.getByText('Noch keine Lektionen vorhanden.')).toBeVisible();
  });

  expect(errors).toEqual([]);
});

test('Swagger-Oberfläche zeigt und ruft die API', async ({ page }) => {
  await page.goto('/api/docs');
  await expect(page.locator('[data-path="/api/units"]')).toBeVisible();

  await page.locator('[data-path="/api/lessons"]').click();
  await page.getByRole('button', { name: 'Try it out' }).click();
  const answer = page.waitForResponse((response) => response.url().endsWith('/api/lessons'));
  await page.getByRole('button', { name: 'Execute' }).click();
  expect((await answer).status()).toBe(200);
});
