import { expect, Page } from '@playwright/test';
import { button, Given, lessonLink, sentencesOf, textField, Then, When } from './fixtures';

/** Lösungen der Sätze, die ein Szenario nennt, ohne ihre Übersetzung anzugeben. */
const UNSTATED_SOLUTIONS: Record<string, string> = {
  'Ich will Tee.': 'Ik wil thee.',
};

/** Sätze für Szenarien, die nur eine Anzahl nennen. */
const SAMPLES: [string, string][] = [
  ['Ich will Tee.', 'Ik wil thee.'],
  ['Wir essen Brot.', 'Wij eten brood.'],
  ['Das ist gut.', 'Dat is goed.'],
];

const WRONG_ANSWER = 'Iets heel anders';
const ACCEPT = 'Meine Antwort war auch richtig';
const ACCEPTED = '✓ Als richtig gespeichert';

const source = (page: Page) => page.locator('.source');
const result = (page: Page) => page.locator('.result');

export function solutionOf(solutions: Map<string, string>, sentence: string): string {
  const solution = solutions.get(sentence) ?? UNSTATED_SOLUTIONS[sentence];
  if (!solution) {
    throw new Error(`Für den Satz „${sentence}“ ist in den Schritten keine Lösung bekannt.`);
  }
  return solution;
}

/** Beginnt von der Übersicht aus eine Einheit der Lektion. */
async function startUnit(page: Page, lesson: string): Promise<void> {
  await page.goto('/');
  await lessonLink(page, lesson).click();
}

export async function openUnit(page: Page, lesson: string): Promise<void> {
  await startUnit(page, lesson);
  await expect(source(page)).toBeVisible();
}

/** Wechselt nötigenfalls von den Kacheln zum Textfeld. */
async function useTextField(page: Page): Promise<void> {
  await expect(textField(page).or(page.locator('.pool'))).toBeVisible();
  if (await page.locator('.pool').isVisible()) {
    await button(page, 'Selbst tippen').click();
    // Erst wenn umgeschaltet ist: Sonst sucht der nächste Aufruf den verschwindenden Knopf.
    await expect(textField(page)).toBeVisible();
  }
}

async function submit(page: Page, answer: string): Promise<void> {
  await useTextField(page);
  await textField(page).fill(answer);
  await button(page, 'Prüfen').click();
}

async function answer(page: Page, text: string): Promise<void> {
  await submit(page, text);
  await expect(result(page)).toBeVisible();
}

async function answerCorrectly(page: Page, solutions: Map<string, string>): Promise<void> {
  await answer(page, solutionOf(solutions, await source(page).innerText()));
}

async function proceed(page: Page): Promise<void> {
  await button(page, 'Weiter').click();
  await expect(result(page)).toBeHidden();
}

/** Klickt und wartet, bis die Anfrage zum Anerkennen beantwortet oder gescheitert ist. */
async function changeAcceptance(page: Page, name: string): Promise<void> {
  const isAcceptance = {
    predicate: (request: { url(): string }) => request.url().endsWith('/accept'),
  };
  const done = Promise.race([
    page.waitForEvent('requestfinished', isAcceptance),
    page.waitForEvent('requestfailed', isAcceptance),
  ]);
  await button(page, name).click();
  await done;
}

/** Wartet, bis die App auf die letzten Eingaben reagiert und neu gezeichnet hat. */
async function rendered(page: Page): Promise<void> {
  await page.evaluate(
    () =>
      new Promise((resolve) =>
        requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve))),
      ),
  );
}

const UNITS = /\/api\/units(\?|$)/;

// Einheit beginnen

Given(
  'ich übe den Satz {string} mit der Lösung {string}',
  async ({ page, api, state }, de: string, nl: string) => {
    state.sentence = de;
    await api.importLesson(state.lesson, { [de]: [nl] });
    await openUnit(page, state.lesson);
    await expect(page.locator('.pool')).toBeVisible();
  },
);

for (const pattern of [
  'ich übe eine Einheit mit {int} Sätzen',
  'ich übe eine Einheit mit {int} neuen Sätzen',
]) {
  Given(pattern, async ({ page, api, state }, count: number) => {
    const sentences = SAMPLES.slice(0, count);
    expect(sentences, 'Beispielsätze in den Schritten').toHaveLength(count);
    state.count = count;
    await api.importLesson(
      state.lesson,
      Object.fromEntries(sentences.map(([de, nl]) => [de, [nl]])),
    );
    await openUnit(page, state.lesson);
    await expect(page.getByText(`1 / ${count}`, { exact: true })).toBeVisible();
  });
}

Given('ich übe eine Einheit mit diesen Sätzen:', async ({ page, api, state }, table) => {
  const sentences = sentencesOf(table);
  state.count = Object.keys(sentences).length;
  await api.importLesson(state.lesson, sentences);
  await openUnit(page, state.lesson);
});

Given(
  'als Wiederholung ist nur noch der Satz {string} offen',
  async ({ page, api, state }, de: string) => {
    state.sentence = de;
    await api.importLesson(state.lesson, { [de]: [solutionOf(api.solutions, de)] });
    await openUnit(page, state.lesson);
    await answer(page, WRONG_ANSWER);
    await proceed(page);
    await expect(page.getByText('Wiederholung, noch 1', { exact: true })).toBeVisible();
  },
);

Given(
  'ich habe eine Einheit der Lektion {string} beendet',
  async ({ page, api, state }, lesson: string) => {
    state.lesson = lesson;
    state.sentence = 'Ich will Tee.';
    await api.importLesson(lesson, { [state.sentence]: ['Ik wil thee.'] });
    // Eine zweite Lektion, damit eine zufällige Einheit nicht als Einheit dieser Lektion durchgeht.
    await api.importLesson('Andere Lektion', { 'Das ist gut.': ['Dat is goed.'] });
    await openUnit(page, lesson);
    await answerCorrectly(page, api.solutions);
    await proceed(page);
    await expect(button(page, 'Noch eine Einheit')).toBeVisible();
  },
);

Given('die Lektion {string} enthält keine Sätze mehr', async ({ api }, lesson: string) => {
  await api.importLesson(lesson, { 'Ich will Tee.': ['Ik wil thee.'] });
  await api.deleteSentence('Ich will Tee.');
});

Given(
  'die Einheit der Lektion {string} lässt sich nicht laden',
  async ({ api, network }, lesson: string) => {
    await api.importLesson(lesson, { 'Ich will Tee.': ['Ik wil thee.'] });
    await network.block(UNITS);
  },
);

Given(
  'eine Einheit der Lektion {string} konnte nicht geladen werden',
  async ({ page, api, network, state }, lesson: string) => {
    state.lesson = lesson;
    state.sentence = 'Ich will Tee.';
    await api.importLesson(lesson, { [state.sentence]: ['Ik wil thee.'] });
    await api.importLesson('Andere Lektion', { 'Das ist gut.': ['Dat is goed.'] });
    await network.block(UNITS);
    await startUnit(page, lesson);
    await expect(page.getByText('Die Einheit konnte nicht geladen werden.')).toBeVisible();
  },
);

When('ich eine Einheit der Lektion {string} beginne', async ({ page }, lesson: string) => {
  await startUnit(page, lesson);
});

When('ich eine zufällige Einheit beginne', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Zufällige Einheit' }).click();
});

When('ich die zufällige Einheit über ein Lesezeichen öffne', async ({ page }) => {
  await page.goto('/ueben');
});

When('die Verbindung wieder steht und ich „Erneut versuchen“ wähle', async ({ page, network }) => {
  await network.restore();
  await button(page, 'Erneut versuchen').click();
});

When('ich „Noch eine Einheit“ wähle', async ({ page }) => {
  await button(page, 'Noch eine Einheit').click();
});

When('ich die Seite neu lade', async ({ page }) => {
  await page.reload();
});

// Antworten

Given('ich habe {string} getippt', async ({ page }, text: string) => {
  await useTextField(page);
  await textField(page).fill(text);
  // Solange „Prüfen“ noch gesperrt ist, bewirkt auch Enter nichts.
  await expect(button(page, 'Prüfen')).toBeEnabled();
});

Given('ich habe den ersten Satz beantwortet', async ({ page, api, state }) => {
  state.sentence = await source(page).innerText();
  await answerCorrectly(page, api.solutions);
});

Given(
  'ich bin nach dem ersten Satz weitergegangen und sehe {string}',
  async ({ page, api }, counter: string) => {
    await answerCorrectly(page, api.solutions);
    await proceed(page);
    await expect(page.getByText(counter, { exact: true })).toBeVisible();
  },
);

Given('ich habe ihn falsch beantwortet', async ({ page }) => {
  await answer(page, WRONG_ANSWER);
});

Given('ich habe ihn falsch beantwortet und die Antwort anerkannt', async ({ page }) => {
  await answer(page, WRONG_ANSWER);
  await changeAcceptance(page, ACCEPT);
  await expect(page.getByText(ACCEPTED)).toBeVisible();
});

Given('der angezeigte Satz wurde inzwischen gelöscht', async ({ page, api, network, state }) => {
  state.sentence = await source(page).innerText();
  await api.deleteSentence(state.sentence);
  network.allow('404 POST /api/attempts');
});

Given(
  'meine Antwort {string} kam wegen einer unterbrochenen Verbindung nicht an',
  async ({ page, network }, text: string) => {
    await useTextField(page);
    await network.block(/\/api\//);
    await submit(page, text);
    await expect(
      page.getByText('Die Antwort konnte nicht geprüft werden. Bitte noch einmal senden.', {
        exact: true,
      }),
    ).toBeVisible();
  },
);

Given('die Verbindung ist unterbrochen', async ({ network }) => {
  await network.block(/\/api\//);
});

When('ich {string} antworte', async ({ page }, text: string) => {
  await submit(page, text);
});

When('ich {string} tippe', async ({ page }, text: string) => {
  await useTextField(page);
  if (text) {
    // Erst ein Wort: Dass „Prüfen“ danach gesperrt ist, zeigt so die Reaktion auf die Eingabe.
    await textField(page).fill('wil');
    await expect(button(page, 'Prüfen')).toBeEnabled();
    await textField(page).fill(text);
  }
  await expect(textField(page)).toHaveValue(text);
});

When('ich ihn falsch beantworte', async ({ page }) => {
  await answer(page, WRONG_ANSWER);
});

When('ich ihn richtig beantworte', async ({ page, api }) => {
  await answerCorrectly(page, api.solutions);
});

When('ich ihn beantworte', async ({ page, api }) => {
  await submit(page, solutionOf(api.solutions, await source(page).innerText()));
});

When('ich den ersten Satz beantworte', async ({ page, api }) => {
  await answerCorrectly(page, api.solutions);
});

When('ich „Weiß ich nicht“ wähle', async ({ page }) => {
  await button(page, 'Weiß ich nicht').click();
  await expect(result(page)).toBeVisible();
});

When('ich weitergehe', async ({ page }) => {
  await proceed(page);
});

When(
  'ich im ersten Durchgang nur {string} falsch beantworte',
  async ({ page, api, state }, wrong: string) => {
    let answeredWrong = false;
    for (let position = 1; position <= state.count; position++) {
      await expect(page.getByText(`${position} / ${state.count}`, { exact: true })).toBeVisible();
      const sentence = await source(page).innerText();
      if (sentence === wrong) {
        answeredWrong = true;
        await answer(page, WRONG_ANSWER);
      } else {
        await answer(page, solutionOf(api.solutions, sentence));
      }
      await proceed(page);
    }
    expect(answeredWrong, `„${wrong}“ kam in der Einheit vor`).toBe(true);
  },
);

When('ich die Wiederholung richtig beantworte', async ({ page, api }) => {
  const repeating = page.getByText(/^\s*Wiederholung, noch \d+\s*$/);
  await expect(repeating).toBeVisible();
  while (await repeating.isVisible()) {
    await answerCorrectly(page, api.solutions);
    await proceed(page);
  }
});

When(
  'die Verbindung wieder steht und ich die Antwort noch einmal sende',
  async ({ page, network }) => {
    await network.restore();
    await button(page, 'Prüfen').click();
  },
);

When('ich „Prüfen“ wähle', async ({ page }) => {
  await button(page, 'Prüfen').click();
});

When('ich Enter drücke', async ({ page }) => {
  await page.keyboard.press('Enter');
});

When('ich Enter gedrückt halte', async ({ page }) => {
  await page.keyboard.down('Enter');
  await expect(result(page)).toBeVisible();
  // Jedes weitere `down` ist eine Wiederholung der gehaltenen Taste, jetzt auf dem Ergebnis.
  for (let repeat = 0; repeat < 3; repeat++) {
    await page.keyboard.down('Enter');
    await rendered(page);
  }
  await page.keyboard.up('Enter');
  await rendered(page);
});

// Anerkennen

When('ich meine Antwort anerkenne', async ({ page }) => {
  await changeAcceptance(page, ACCEPT);
});

When('ich das Anerkennen rückgängig mache', async ({ page }) => {
  await changeAcceptance(page, 'Rückgängig');
});

Then('wird „Meine Antwort war auch richtig“ angeboten', async ({ page }) => {
  await expect(button(page, ACCEPT)).toBeVisible();
});

Then('wird „Meine Antwort war auch richtig“ nicht angeboten', async ({ page }) => {
  await expect(button(page, 'Weiter')).toBeVisible();
  await expect(button(page, ACCEPT)).toHaveCount(0);
});

Then('kann ich das Anerkennen nicht mehr rückgängig machen', async ({ page }) => {
  await expect(button(page, 'Noch eine Einheit')).toBeVisible();
  await expect(button(page, 'Rückgängig')).toHaveCount(0);
});

// Ergebnis und Ablauf

Then('sehe ich {string}', async ({ page }, text: string) => {
  await expect(page.getByText(text, { exact: true })).toBeVisible();
});

Then('dabei steht {string}', async ({ page }, text: string) => {
  await expect(page.getByText(text, { exact: true })).toBeVisible();
});

Then('meine Antwort {string} ist noch zu sehen', async ({ page }, text: string) => {
  await expect(page.locator('.answer')).toBeVisible();
  await expect(page.locator('.answer')).toHaveText(text);
});

Then('meine Antwort {string} steht noch im Textfeld', async ({ page }, text: string) => {
  await expect(textField(page)).toHaveValue(text);
});

Then('kann ich die Antwort nicht prüfen', async ({ page }) => {
  await expect(button(page, 'Prüfen')).toBeDisabled();
});

Then('sehe ich den nächsten Satz', async ({ page, state }) => {
  await expect(source(page)).not.toHaveText(state.sentence);
  await expect(source(page)).toBeVisible();
  await expect(page.getByText('2 / 2', { exact: true })).toBeVisible();
  await expect(result(page)).toBeHidden();
});

Then('der Satz {string} wird noch einmal abgefragt', async ({ page }, sentence: string) => {
  await expect(source(page)).toHaveText(sentence);
  await expect(button(page, 'Prüfen')).toBeVisible();
  await expect(result(page)).toBeHidden();
});

Then('ist die Einheit zu Ende', async ({ page }) => {
  await expect(button(page, 'Noch eine Einheit')).toBeVisible();
  await expect(page.getByText(/im ersten Versuch richtig/)).toBeVisible();
  await expect(source(page)).toHaveCount(0);
});

Then('unter {string} steht nur {string}', async ({ page }, heading: string, sentence: string) => {
  const list = page
    .getByRole('heading', { name: heading, exact: true })
    .locator('xpath=following-sibling::ul[1]');
  await expect(list).toBeVisible();
  await expect(list.getByRole('listitem')).toHaveText([sentence]);
});

Then('beginnt eine neue Einheit der Lektion {string}', async ({ page, state }, lesson: string) => {
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(lesson);
  await expect(page.getByText('1 / 1', { exact: true })).toBeVisible();
  await expect(source(page)).toHaveText(state.sentence);
  await expect(button(page, 'Prüfen')).toBeVisible();
  await expect(result(page)).toBeHidden();
});

Then('es geht mit dem anderen Satz weiter', async ({ page, api, state }) => {
  const others = [...api.solutions.keys()].filter((sentence) => sentence !== state.sentence);
  expect(others).toHaveLength(1);
  await expect(source(page)).toHaveText(others[0]);
  await expect(page.getByText('1 / 1', { exact: true })).toBeVisible();
  await expect(button(page, 'Weiß ich nicht')).toBeEnabled();
});

Then('in der Übersicht sind nur noch {int} Sätze neu', async ({ page, state }, count: number) => {
  await page.goto('/');
  await expect(lessonLink(page, state.lesson)).toContainText(new RegExp(`· ${count}\\s+neu`));
});
