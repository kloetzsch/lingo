import { expect, Locator, Page } from '@playwright/test';
import { button, Given, lessonLink, sentencesOf, Then, When } from './fixtures';

const LESSONS = /\/api\/lessons$/;
const LESSON_SENTENCES = /\/api\/lessons\/\d+\/sentences$/;

const jsonField = (page: Page) => page.getByLabel('JSON');
const titles = (page: Page) => page.locator('mat-panel-title');
const panel = (page: Page, title: string) =>
  page.locator('mat-expansion-panel').filter({ has: page.getByText(title, { exact: true }) });
/** Die deutschen Sätze in der aufgeklappten Lektion. */
const sources = (lesson: Locator) => lesson.locator('li strong');

/** @param count Zahl verschiedener Sätze */
function lessonJson(title: string | undefined, count: number): string {
  const sentences = Array.from({ length: count }, (_, index) => ({
    de: `Satz ${index + 1}.`,
    nl: [`Zin ${index + 1}.`],
  }));
  return JSON.stringify({ title, sentences });
}

async function paste(page: Page, json: string): Promise<void> {
  await page.goto('/verwaltung');
  await jsonField(page).fill(json);
}

const message = (page: Page) => page.locator('mat-snack-bar-container');

/** Prüft und wartet auf das Ergebnis oder die Meldung, dass die Prüfung scheiterte. */
async function check(page: Page): Promise<void> {
  await button(page, 'Prüfen').click();
  const report = page.getByText(/^\s*(✓ „|✗ Das JSON enthält Fehler)/);
  const failure = page.getByText('Das JSON konnte nicht geprüft werden.', { exact: true });
  await expect(report.or(failure)).toBeVisible();
}

/** Öffnet die Verwaltung, ohne eine schon offene neu zu laden. */
async function openAdmin(page: Page): Promise<void> {
  if (!page.url().endsWith('/verwaltung')) {
    await page.goto('/verwaltung');
  }
}

/** Klappt die Lektion auf, ohne auf ihre Sätze zu warten. */
async function openPanel(page: Page, title: string): Promise<Locator> {
  await openAdmin(page);
  const lesson = panel(page, title);
  const header = lesson.locator('mat-expansion-panel-header');
  await expect(header).toBeVisible();
  if ((await header.getAttribute('aria-expanded')) !== 'true') {
    await header.click();
  }
  return lesson;
}

async function expand(page: Page, title: string): Promise<Locator> {
  const lesson = await openPanel(page, title);
  await expect(sources(lesson).first()).toBeVisible();
  return lesson;
}

/** Klickt, beantwortet die Rückfrage und prüft ihren Wortlaut, falls das Szenario ihn nennt. */
async function answerDialog(
  page: Page,
  target: Locator,
  accept: boolean,
  question?: string,
): Promise<void> {
  const asked: string[] = [];
  page.once('dialog', async (dialog) => {
    asked.push(`${dialog.type()}: ${dialog.message()}`);
    await (accept ? dialog.accept() : dialog.dismiss());
  });
  await target.click();
  await expect.poll(() => asked.length, 'Zahl der Rückfragen').toBe(1);
  if (question !== undefined) {
    expect(asked).toEqual([`confirm: ${question}`]);
  }
}

const deleteSentence = (page: Page, sentence: string) => button(page, `Satz „${sentence}“ löschen`);
const deleteLesson = (page: Page, title: string) => button(page, `Lektion „${title}“ löschen`);

/** Klickt auf „Prompt kopieren“ und wartet auf die Meldung, ob es gelungen ist. */
async function clickCopy(page: Page): Promise<void> {
  await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
  await page.goto('/verwaltung');
  // Die Zwischenablage kann noch den Prompt eines früheren Szenarios enthalten.
  await page.evaluate(() => navigator.clipboard.writeText(''));
  await button(page, 'Prompt kopieren').click();
  await expect(message(page)).toBeVisible();
}

async function copyPrompt(page: Page): Promise<string> {
  await clickCopy(page);
  await expect.poll(() => clipboard(page), 'Zwischenablage').not.toBe('');
  return clipboard(page);
}

const clipboard = (page: Page) => page.evaluate(() => navigator.clipboard.readText());

// Importieren

Given(
  'ich habe das JSON der Lektion {string} mit {int} Satz/Sätzen eingefügt',
  async ({ page, state }, title: string, count: number) => {
    state.json = lessonJson(title, count);
    await paste(page, state.json);
  },
);

Given(
  'ich habe das JSON der Lektion {string} mit diesen Sätzen eingefügt:',
  async ({ page, state }, title: string, table) => {
    const sentences = Object.entries(sentencesOf(table)).map(([de, nl]) => ({ de, nl }));
    state.json = JSON.stringify({ title, sentences });
    await paste(page, state.json);
  },
);

Given('ich habe das JSON einer Lektion ohne Titel eingefügt', async ({ page, state }) => {
  state.json = lessonJson(undefined, 1);
  await paste(page, state.json);
});

Given('ich habe das JSON einer Lektion ohne Fehler geprüft', async ({ page, state }) => {
  state.json = lessonJson('Höflich', 2);
  await paste(page, state.json);
  await check(page);
  await expect(page.getByText('keine Fehler')).toBeVisible();
  await expect(button(page, 'Importieren')).toBeEnabled();
});

When('ich das JSON einer Lektion einfüge', async ({ page, state }) => {
  state.json = lessonJson('Höflich', 2);
  await paste(page, state.json);
});

When('ich es prüfe', async ({ page }) => {
  await check(page);
});

When('ich es ändere', async ({ page }) => {
  await jsonField(page).fill(lessonJson('Höflich', 3));
});

When('ich es importiere', async ({ page }) => {
  await button(page, 'Importieren').click();
});

Then('kann ich es noch nicht importieren', async ({ page }) => {
  // „Prüfen“ ist frei, also hat die Seite das JSON übernommen und wartet auf keine Antwort.
  await expect(button(page, 'Prüfen')).toBeEnabled();
  await expect(button(page, 'Importieren')).toBeDisabled();
});

Then('ich kann es importieren', async ({ page }) => {
  await expect(button(page, 'Importieren')).toBeEnabled();
});

Then('das Feld für das JSON ist leer', async ({ page }) => {
  await expect(jsonField(page)).toHaveValue('');
});

Then('das JSON steht noch im Feld', async ({ page, state }) => {
  await expect(jsonField(page)).toHaveValue(state.json);
});

Then('die Lektion {string} steht in der Liste', async ({ page }, title: string) => {
  await expect(titles(page).getByText(title, { exact: true })).toBeVisible();
});

// Prompt

Given('ich habe das Beispiel aus dem Prompt als JSON eingefügt', async ({ page }) => {
  const prompt = await copyPrompt(page);
  const example = prompt.slice(prompt.indexOf('{'), prompt.lastIndexOf('}') + 1);
  expect(example, 'Beispiel im Prompt').not.toBe('');
  await jsonField(page).fill(example);
});

Given('der Browser lässt das Kopieren nicht zu', async ({ page }) => {
  // So meldet ein Browser der App, dass er nicht kopiert hat.
  await page.addInitScript(() => {
    document.execCommand = () => false;
  });
});

When('ich den Prompt kopiere', async ({ page }) => {
  await clickCopy(page);
});

Then('der Prompt liegt in der Zwischenablage', async ({ page }) => {
  // Am Platz für das Thema und am Beispiel als Prompt für eine Lektion zu erkennen.
  await expect.poll(() => clipboard(page)).toContain('[THEMA]');
  await expect.poll(() => clipboard(page)).toContain('"sentences"');
});

Then('stehen im Prompt diese Vorgaben:', async ({ page }, table) => {
  const prompt = await clipboard(page);
  for (const row of table.hashes()) {
    expect.soft(prompt, row['Vorgabe']).toContain(row['Wortlaut']);
  }
});

Then(
  'das Beispiel enthält einen kurzen, einen mittellangen und einen langen Satz',
  async ({ page }) => {
    const example: { sentences: { de: string }[] } = JSON.parse(await jsonField(page).inputValue());
    const lengths = example.sentences.map((sentence) => sentence.de.trim().split(/\s+/).length);
    // Die Grenzen aus den Vorgaben: 3 bis 6, 7 bis 12, ab 13 Wörtern.
    expect(
      lengths.filter((length) => length >= 3 && length <= 6),
      'kurze Sätze',
    ).not.toEqual([]);
    expect(
      lengths.filter((length) => length >= 7 && length <= 12),
      'mittellange Sätze',
    ).not.toEqual([]);
    expect(
      lengths.filter((length) => length >= 13),
      'lange Sätze',
    ).not.toEqual([]);
  },
);

// Übersicht

Given(
  'es gibt die Lektionen {string} und {string}',
  async ({ api }, first: string, second: string) => {
    await api.importLesson(first, { 'Ich will Tee.': ['Ik wil thee.'] });
    await api.importLesson(second, { 'Wir essen Brot.': ['Wij eten brood.'] });
  },
);

Given('es gibt noch keine Lektionen', async ({ api }) => {
  await api.deleteLessons();
});

Given('die Lektionen lassen sich nicht laden', async ({ network }) => {
  await network.block(LESSONS);
});

When('ich die Übersicht öffne', async ({ page }) => {
  await page.goto('/');
});

Then('heißt die Einheit {string}', async ({ page }, title: string) => {
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(title);
});

Then('ich komme von dort zur Verwaltung', async ({ page }) => {
  // Der Verweis im Inhalt der Seite, nicht der in der Kopfzeile.
  await page.getByRole('main').getByRole('link').click();
  await expect(page).toHaveURL(/\/verwaltung$/);
  await expect(page.getByRole('heading', { name: 'Lektionen', exact: true })).toBeVisible();
});

// Verwalten

Given('die Lektion {string} enthält diese Sätze:', async ({ api, state }, title: string, table) => {
  state.lesson = title;
  await api.importLesson(title, sentencesOf(table));
});

Given('die Sätze der Lektion lassen sich nicht laden', async ({ network }) => {
  await network.block(LESSON_SENTENCES);
});

Given('ich habe ihn danach gelöscht', async ({ api, state }) => {
  await api.deleteSentence(state.sentence);
});

Given(
  'ich habe die Lektion {string} in der Verwaltung aufgeklappt',
  async ({ page }, title: string) => {
    await expand(page, title);
  },
);

When('ich die Lektion {string} in der Verwaltung aufklappe', async ({ page }, title: string) => {
  const lesson = await openPanel(page, title);
  await expect(sources(lesson).or(message(page)).first()).toBeVisible();
});

When('ich die Verwaltung öffne', async ({ page }) => {
  await page.goto('/verwaltung');
});

When(
  'ich den Satz {string} lösche und die Rückfrage {string} bestätige',
  async ({ page, state }, sentence: string, question: string) => {
    await expand(page, state.lesson);
    await answerDialog(page, deleteSentence(page, sentence), true, question);
  },
);

When(
  'ich den Satz {string} lösche, aber die Rückfrage ablehne',
  async ({ page, state }, sentence: string) => {
    await expand(page, state.lesson);
    await answerDialog(page, deleteSentence(page, sentence), false);
  },
);

When(
  'ich die Lektion {string} lösche und die Rückfrage {string} bestätige',
  async ({ page }, title: string, question: string) => {
    await openAdmin(page);
    await answerDialog(page, deleteLesson(page, title), true, question);
  },
);

When(
  'ich die Lektion {string} lösche, aber die Rückfrage ablehne',
  async ({ page }, title: string) => {
    await openAdmin(page);
    await answerDialog(page, deleteLesson(page, title), false);
  },
);

When('ich seine Lektion noch einmal importiere', async ({ page, api, state }) => {
  const json = JSON.stringify({
    title: state.lesson,
    sentences: [{ de: state.sentence, nl: [api.solutions.get(state.sentence)] }],
  });
  await paste(page, json);
  await check(page);
  await button(page, 'Importieren').click();
  await expect(page.getByText(`„${state.lesson}“ importiert`)).toBeVisible();
});

Then('die Lektion zeigt diese Sätze:', async ({ page, state }, table) => {
  const rows: Record<string, string>[] = table.hashes();
  const items = panel(page, state.lesson).getByRole('listitem');
  await expect(items).toHaveCount(rows.length);
  for (const [index, row] of rows.entries()) {
    await expect(items.nth(index)).toBeVisible();
    await expect(items.nth(index).locator('strong')).toHaveText(row['Deutsch']);
    await expect(items.nth(index).locator('[lang="nl"]')).toHaveText(
      row['Niederländisch'].split(' / '),
    );
  }
});

Then('gibt es nur noch den Satz {string}', async ({ page, state }, sentence: string) => {
  await expect(sources(panel(page, state.lesson))).toHaveText([sentence]);
  // Auch nach dem Neuladen: Der andere ist wirklich gelöscht, nicht nur ausgeblendet.
  await page.reload();
  await expect(sources(await expand(page, state.lesson))).toHaveText([sentence]);
});

Then('gibt es den Satz {string} noch', async ({ page, network, state }, sentence: string) => {
  await page.reload();
  await expect(
    sources(await expand(page, state.lesson)).getByText(sentence, { exact: true }),
  ).toBeVisible();
  expect(network.deletions, 'Löschanfragen').toHaveLength(0);
});

Then('gibt es nur noch die Lektion {string}', async ({ page }, title: string) => {
  await expect(titles(page)).toHaveText([title]);
  await page.reload();
  await expect(titles(page)).toHaveText([title]);
});

Then('gibt es die Lektion {string} noch', async ({ page, network }, title: string) => {
  await page.reload();
  await expect(titles(page).getByText(title, { exact: true })).toBeVisible();
  expect(network.deletions, 'Löschanfragen').toHaveLength(0);
});

/** Die Meldung zeigt, dass die App das Scheitern verarbeitet hat; vorher stünde der Eintrag ohnehin da. */
const failureHandled = (page: Page) =>
  expect(message(page)).toBeVisible();

Then('ich sehe nicht {string}', async ({ page }, text: string) => {
  await failureHandled(page);
  await expect(page.getByText(text, { exact: true })).toHaveCount(0);
});

Then('zeigt die Liste den Satz {string} noch', async ({ page, state }, sentence: string) => {
  await failureHandled(page);
  await expect(
    sources(panel(page, state.lesson)).getByText(sentence, { exact: true }),
  ).toBeVisible();
});

Then('zeigt die Liste die Lektion {string} noch', async ({ page }, title: string) => {
  await failureHandled(page);
  await expect(titles(page).getByText(title, { exact: true })).toBeVisible();
});

Then('ist der Satz {string} wieder neu', async ({ page, state }, sentence: string) => {
  await page.goto('/');
  const lesson = lessonLink(page, state.lesson);
  await expect(lesson).toContainText(/\b1 Satz · 0 fällig ·\s+1 neu/);
  await lesson.click();
  await expect(page.locator('.source')).toHaveText(sentence);
  // Ein neuer Satz beginnt mit Kacheln.
  await expect(page.locator('.pool').getByRole('button').first()).toBeVisible();
});
