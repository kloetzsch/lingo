import { expect, Locator, Page } from '@playwright/test';
import { button, Given, textField, Then, When } from './fixtures';
import { openUnit, solutionOf } from './practice';

const TILES = /\/api\/sentences\/\d+\/tiles$/;

const pool = (page: Page) => page.locator('.pool');
/** Die noch liegenden Kacheln; angetippte sind unsichtbar und zählen nicht. */
const poolTiles = (page: Page) => pool(page).getByRole('button');
const sentenceTiles = (page: Page) => page.locator('.sentence').getByRole('button');
const tile = (area: Locator, word: string) => area.getByRole('button', { name: word, exact: true });

const words = (text: string) => text.split(' ');

async function tap(page: Page, word: string): Promise<void> {
  const tapped = await sentenceTiles(page).count();
  await tile(pool(page), word).first().click();
  await expect(sentenceTiles(page)).toHaveCount(tapped + 1);
}

/** Alle Kacheln des Vorrats, auch angetippte, mit ihrer Lage im Vorrat. */
async function poolLayout(page: Page): Promise<{ word: string; x: number; y: number }[]> {
  return pool(page).evaluate((element) => {
    const origin = element.getBoundingClientRect();
    return Array.from(element.querySelectorAll('button'), (button) => {
      const box = button.getBoundingClientRect();
      return { word: button.textContent!.trim(), x: box.x - origin.x, y: box.y - origin.y };
    });
  });
}

Given('der Satz {string} wurde noch nie geübt', async ({ api, state }, de: string) => {
  state.sentence = de;
  await api.importLesson(state.lesson, { [de]: [solutionOf(api.solutions, de)] });
});

Given('der Satz {string} wurde schon geübt', async ({ api, state }, de: string) => {
  state.sentence = de;
  await api.importLesson(state.lesson, { [de]: [solutionOf(api.solutions, de)] });
  await api.practise(de);
});

Given('ich soll {string} aus Kacheln legen', async ({ page, api, state }, nl: string) => {
  state.sentence = 'Lege diesen Satz.';
  await api.importLesson(state.lesson, { [state.sentence]: [nl] });
  await openUnit(page, state.lesson);
  await expect(poolTiles(page).first()).toBeVisible();
});

Given('im Satz steht {string}', async ({ page, state }, text: string) => {
  state.pool = await poolLayout(page);
  for (const word of words(text)) {
    await tap(page, word);
  }
  await expect(sentenceTiles(page)).toHaveText(words(text));
});

Given('im Satz steht über mehrere Zeilen {string}', async ({ page }, text: string) => {
  // Schmales Fenster wie auf dem Telefon, damit der Satz sicher umbricht.
  await page.setViewportSize({ width: 400, height: 800 });
  for (const word of words(text)) {
    await tap(page, word);
  }
  await expect(sentenceTiles(page)).toHaveText(words(text));
  const first = (await sentenceTiles(page).first().boundingBox())!;
  const last = (await sentenceTiles(page).last().boundingBox())!;
  expect(last.y, 'das letzte Wort steht in einer tieferen Zeile').toBeGreaterThanOrEqual(
    first.y + first.height,
  );
});

Given('seine Kacheln lassen sich nicht laden', async ({ network }) => {
  await network.block(TILES);
});

Given('seine Kacheln laden noch', async ({ network }) => {
  await network.hold(TILES);
});

When('ich ihn übe', async ({ page, state }) => {
  await openUnit(page, state.lesson);
  await expect(page.locator('.source')).toHaveText(state.sentence);
});

When('ich mir die Kacheln zeigen lasse', async ({ page }) => {
  await button(page, 'Kacheln zeigen').click();
  await expect(pool(page)).toBeVisible();
});

When('ich zum Tippen wechsle', async ({ page }) => {
  await button(page, 'Selbst tippen').click();
  await expect(pool(page)).toBeHidden();
});

When(
  'ich nacheinander {string} und {string} antippe',
  async ({ page, state }, first: string, second: string) => {
    state.pool = await poolLayout(page);
    await tap(page, first);
    await tap(page, second);
  },
);

When('ich im Satz {string} antippe', async ({ page }, word: string) => {
  await tile(page.locator('.sentence'), word).click();
});

When('ich eine der beiden Kacheln {string} antippe', async ({ page }, word: string) => {
  await expect(tile(pool(page), word)).toHaveCount(2);
  await tap(page, word);
});

When('ich {string} vor {string} ziehe', async ({ page }, word: string, before: string) => {
  const from = (await tile(page.locator('.sentence'), word).boundingBox())!;
  const to = (await tile(page.locator('.sentence'), before).boundingBox())!;
  await page.mouse.move(from.x + from.width / 2, from.y + from.height / 2);
  await page.mouse.down();
  // In mehreren Bewegungen, damit das CDK das Ziehen erkennt und unterwegs sortiert.
  await page.mouse.move(to.x + to.width / 4, to.y + to.height / 2, { steps: 20 });
  await page.mouse.up();
});

When('ich die Leertaste drücke, bis der Vorrat leer ist', async ({ page, state }) => {
  await expect(poolTiles(page).first()).toBeVisible();
  state.count = await poolTiles(page).count();
  for (let left = state.count; left > 0; left--) {
    // Erst wenn der Fokus auf der nächsten Kachel liegt, sonst geht der Druck ins Leere.
    await expect(pool(page).locator('button:focus')).toBeVisible();
    await page.keyboard.press('Space');
    await expect(poolTiles(page)).toHaveCount(left - 1);
  }
});

Then('beantworte ich ihn mit Kacheln', async ({ page }) => {
  await expect(poolTiles(page).first()).toBeVisible();
  await expect(textField(page)).toHaveCount(0);
});

Then('beantworte ich ihn mit dem Textfeld', async ({ page }) => {
  // Solange Kacheln laden, fehlt der Knopf (neuer Satz) oder ist gesperrt (sonst). Ist er frei,
  // steht fest, dass das Textfeld bleibt.
  await expect(button(page, 'Kacheln zeigen')).toBeEnabled();
  await expect(textField(page)).toBeEditable();
  await expect(pool(page)).toHaveCount(0);
});

Then('das Textfeld ist leer', async ({ page }) => {
  await expect(textField(page)).toHaveValue('');
});

Then('steht im Satz {string}', async ({ page }, text: string) => {
  await expect(sentenceTiles(page)).toHaveText(words(text));
});

Then('zählt das als Antwort mit Kacheln', async ({ page, network }) => {
  await expect(page.locator('.result')).toBeVisible();
  expect(network.attempts).toHaveLength(1);
  expect(network.attempts[0].postDataJSON().usedTiles).toBe(true);
});

Then('im Vorrat bleiben an ihrer Stelle Lücken', async ({ page, state }) => {
  const tapped = await sentenceTiles(page).allInnerTexts();
  await expect(poolTiles(page)).toHaveCount(state.pool.length - tapped.length);
  for (const word of tapped) {
    await expect(tile(pool(page), word.trim())).toHaveCount(0);
  }
  // Auch die angetippten Kacheln nehmen noch ihren Platz ein, nichts rückt nach.
  expect(await poolLayout(page)).toEqual(state.pool);
});

Then('{string} liegt wieder an seinem Platz im Vorrat', async ({ page, state }, word: string) => {
  await expect(tile(pool(page), word)).toBeVisible();
  const before = state.pool.find((entry) => entry.word === word);
  expect((await poolLayout(page)).find((entry) => entry.word === word)).toEqual(before);
  expect((await poolLayout(page)).map((entry) => entry.word)).toEqual(
    state.pool.map((entry) => entry.word),
  );
});

Then('die andere Kachel {string} liegt noch im Vorrat', async ({ page }, word: string) => {
  await expect(tile(pool(page), word)).toHaveCount(1);
});

Then('stehen alle Kacheln im Satz', async ({ page, state }) => {
  await expect(sentenceTiles(page)).toHaveCount(state.count);
  await expect(poolTiles(page)).toHaveCount(0);
  const inPool = (await poolLayout(page)).map((entry) => entry.word);
  const inSentence = (await sentenceTiles(page).allInnerTexts()).map((word) => word.trim());
  expect(inSentence.sort()).toEqual(inPool.sort());
});

Then('sehe ich noch kein Textfeld', async ({ page, network }) => {
  await expect(page.locator('.source')).toBeVisible();
  // Die Seite wartet wirklich noch auf die Kacheln.
  await expect.poll(() => network.heldCount).toBe(1);
  await expect(textField(page)).toHaveCount(0);
  await network.release();
  await expect(poolTiles(page).first()).toBeVisible();
  await expect(textField(page)).toHaveCount(0);
});
