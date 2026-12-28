import { APIRequestContext, expect } from '@playwright/test';
import { createBdd, test as base } from 'playwright-bdd';

/** Legt die Daten eines Szenarios direkt über die API an. */
class Api {
  constructor(private readonly request: APIRequestContext) {}

  /** @param sentences je deutschem Satz die erlaubten Übersetzungen */
  async importLesson(title: string, sentences: Record<string, string[]>): Promise<void> {
    const json = JSON.stringify({
      title,
      sentences: Object.entries(sentences).map(([de, nl]) => ({ de, nl })),
    });
    await expect(await this.request.post('/api/lessons/import', { data: { json } })).toBeOK();
  }

  /** Beantwortet den Satz einmal richtig und ohne Kacheln. */
  async practise(source: string): Promise<void> {
    for (const lesson of await this.get<{ id: number }[]>('/api/lessons')) {
      const sentences = await this.get<{ id: number; source: string; variants: string[] }[]>(
        `/api/lessons/${lesson.id}/sentences`,
      );
      const sentence = sentences.find((candidate) => candidate.source === source);
      if (sentence) {
        const data = {
          id: crypto.randomUUID(),
          sentenceId: sentence.id,
          answer: sentence.variants[0],
          usedTiles: false,
          isRepeat: false,
        };
        await expect(await this.request.post('/api/attempts', { data })).toBeOK();
        return;
      }
    }
    throw new Error(`Den Satz „${source}“ gibt es nicht.`);
  }

  async deleteLessons(): Promise<void> {
    for (const lesson of await this.get<{ id: number }[]>('/api/lessons')) {
      await expect(await this.request.delete(`/api/lessons/${lesson.id}`)).toBeOK();
    }
  }

  private async get<T>(url: string): Promise<T> {
    const response = await this.request.get(url);
    await expect(response).toBeOK();
    return response.json();
  }
}

export const test = base.extend<{ api: Api }>({
  api: [
    async ({ request }, use) => {
      const api = new Api(request);
      await api.deleteLessons();
      await use(api);
      // Auch danach, damit die übrigen Tests eine leere App vorfinden.
      await api.deleteLessons();
    },
    { auto: true },
  ],
  page: async ({ page }, use) => {
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    // Angular fängt Fehler der App selbst ab: Sie erscheinen nicht als pageerror, nur in der Konsole.
    page.on('console', (message) => {
      if (message.type() === 'error' && message.text().startsWith('ERROR')) {
        errors.push(message.text());
      }
    });
    await use(page);
    expect(errors, 'JavaScript-Fehler auf der Seite').toEqual([]);
  },
});

export const { Given, When, Then } = createBdd(test);
