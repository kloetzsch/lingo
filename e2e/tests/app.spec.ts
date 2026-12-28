import { expect, Page, test } from '@playwright/test';

const SOLUTIONS: Record<string, string> = {
  'Ich will Tee.': 'Ik wil thee.',
  'Wir trinken Kaffee.': 'Wij drinken koffie.',
};

const LESSON = {
  title: 'Gesamttest',
  sentences: Object.entries(SOLUTIONS).map(([de, nl]) => ({ de, nl: [nl] })),
};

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

test('Lektion importieren, üben und löschen', async ({ page }) => {
  const errors = collectApiErrors(page);
  const button = (name: string) => page.getByRole('button', { name, exact: true });
  /** Die Reihenfolge der Sätze ist zufällig, die Lösung richtet sich nach dem angezeigten Satz. */
  const solution = async () => SOLUTIONS[(await page.locator('.source').innerText()).trim()];

  await test.step('importieren', async () => {
    await page.goto('/verwaltung');
    await page.getByLabel('JSON').fill(JSON.stringify(LESSON));
    await button('Prüfen').click();
    await expect(page.getByText('✓ „Gesamttest“, 2 Sätze, keine Fehler')).toBeVisible();
    await button('Importieren').click();
    await expect(page.getByText('„Gesamttest“ importiert')).toBeVisible();
  });

  await test.step('mit Kacheln richtig antworten', async () => {
    await page.goto('/');
    await page.getByRole('link', { name: 'Gesamttest' }).click();
    await expect(page.getByText('1 / 2')).toBeVisible();
    const words = (await solution()).replace('.', '').split(' ');
    for (const word of words) {
      // Das erste Wort steht auf der Kachel klein.
      const tile = page.locator('.pool').getByRole('button', { name: word });
      await tile.first().click();
    }
    await button('Prüfen').click();
    await expect(page.getByText('✓ Richtig')).toBeVisible();
    await button('Weiter').click();
  });

  await test.step('falsche Antwort anerkennen und zurücknehmen', async () => {
    await expect(page.getByText('2 / 2')).toBeVisible();
    await button('Selbst tippen').click();
    await page.getByLabel('Auf Niederländisch').fill('Iets heel anders');
    await button('Prüfen').click();
    await expect(page.getByText('✗ Noch nicht richtig')).toBeVisible();
    await button('Meine Antwort war auch richtig').click();
    await expect(page.getByText('✓ Als richtig gespeichert')).toBeVisible();
    await button('Rückgängig').click();
    await expect(page.getByText('✗ Noch nicht richtig')).toBeVisible();
    await button('Weiter').click();
  });

  await test.step('Wiederholung richtig beantworten', async () => {
    await expect(page.getByText('Wiederholung, noch 1')).toBeVisible();
    await page.getByLabel('Auf Niederländisch').fill(await solution());
    await button('Prüfen').click();
    await expect(page.getByText('✓ Richtig')).toBeVisible();
    await button('Weiter').click();
    await expect(page.getByText('1 von 2 im ersten Versuch richtig')).toBeVisible();
  });

  await test.step('löschen', async () => {
    page.on('dialog', (dialog) => dialog.accept());
    await page.goto('/verwaltung');
    await page.getByRole('button', { name: /^Gesamttest/ }).click();
    await button('Satz „Ich will Tee.“ löschen').click();
    await expect(page.getByText('1 Sätze')).toBeVisible();
    await expect(page.getByText('Ich will Tee.')).toBeHidden();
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
