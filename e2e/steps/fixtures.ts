import { APIRequestContext, expect, Page, Request, Route } from '@playwright/test';
import { createBdd, DataTable, test as base } from 'playwright-bdd';

/** Legt die Daten eines Szenarios direkt über die API an. */
class Api {
  /** Hauptlösung je deutschem Satz aller angelegten Lektionen. */
  readonly solutions = new Map<string, string>();

  constructor(private readonly request: APIRequestContext) {}

  /** @param sentences je deutschem Satz die erlaubten Übersetzungen */
  async importLesson(title: string, sentences: Record<string, string[]>): Promise<void> {
    const json = JSON.stringify({
      title,
      sentences: Object.entries(sentences).map(([de, nl]) => ({ de, nl })),
    });
    await expect(await this.request.post('/api/lessons/import', { data: { json } })).toBeOK();
    for (const [de, nl] of Object.entries(sentences)) {
      this.solutions.set(de, nl[0]);
    }
  }

  /** Beantwortet den Satz einmal richtig und ohne Kacheln. */
  async practise(source: string): Promise<void> {
    const sentence = await this.find(source);
    const data = {
      id: crypto.randomUUID(),
      sentenceId: sentence.id,
      answer: sentence.variants[0],
      usedTiles: false,
      isRepeat: false,
    };
    await expect(await this.request.post('/api/attempts', { data })).toBeOK();
  }

  async deleteSentence(source: string): Promise<void> {
    const sentence = await this.find(source);
    await expect(await this.request.delete(`/api/sentences/${sentence.id}`)).toBeOK();
  }

  async deleteLessons(): Promise<void> {
    for (const lesson of await this.get<{ id: number }[]>('/api/lessons')) {
      await expect(await this.request.delete(`/api/lessons/${lesson.id}`)).toBeOK();
    }
  }

  private async find(source: string): Promise<{ id: number; variants: string[] }> {
    for (const lesson of await this.get<{ id: number }[]>('/api/lessons')) {
      const sentences = await this.get<{ id: number; source: string; variants: string[] }[]>(
        `/api/lessons/${lesson.id}/sentences`,
      );
      const sentence = sentences.find((candidate) => candidate.source === source);
      if (sentence) {
        return sentence;
      }
    }
    throw new Error(`Den Satz „${source}“ gibt es nicht.`);
  }

  private async get<T>(url: string): Promise<T> {
    const response = await this.request.get(url);
    await expect(response).toBeOK();
    return response.json();
  }
}

/**
 * Überwacht die Seite und stört auf Wunsch ihre Verbindung. Die Oberfläche zeigt nicht jeden Fehler,
 * deshalb zählen auch JavaScript-Fehler und Antworten der API; nur selbst herbeigeführte sind erlaubt.
 */
class Network {
  readonly errors: string[] = [];
  /** Alle von der Seite gesendeten Antworten. */
  readonly attempts: Request[] = [];
  /** Alle von der Seite gesendeten Löschanfragen. */
  readonly deletions: Request[] = [];
  private readonly simulated = new Set<Request>();
  private readonly allowed: string[] = [];
  private readonly held: Route[] = [];

  constructor(private readonly page: Page) {
    page.on('pageerror', (error) => this.errors.push(error.message));
    // Angular fängt Fehler der App selbst ab: Sie erscheinen nicht als pageerror, nur in der Konsole.
    page.on('console', (message) => {
      if (message.type() === 'error' && message.text().startsWith('ERROR')) {
        this.errors.push(message.text());
      }
    });
    page.on('request', (request) => {
      if (request.method() === 'DELETE') {
        this.deletions.push(request);
      } else if (request.method() === 'POST' && request.url().endsWith('/api/attempts')) {
        this.attempts.push(request);
      }
    });
    page.on('response', (response) => {
      const { pathname } = new URL(response.url());
      const error = `${response.status()} ${response.request().method()} ${pathname}`;
      if (
        pathname.startsWith('/api/') &&
        response.status() >= 400 &&
        !this.allowed.includes(error)
      ) {
        this.errors.push(error);
      }
    });
    page.on('requestfailed', (request) => {
      // Beim Seitenwechsel bricht der Browser laufende Anfragen ab, das ist kein Fehler.
      const reason = request.failure()?.errorText;
      if (reason !== 'net::ERR_ABORTED' && !this.simulated.has(request)) {
        this.errors.push(`${reason} ${request.url()}`);
      }
    });
  }

  /** Anfragen an diese Adressen kommen ab jetzt nicht mehr an. */
  async block(url: RegExp): Promise<void> {
    await this.page.route(url, (route) => {
      this.simulated.add(route.request());
      return route.abort();
    });
  }

  /** Anfragen an diese Adressen bleiben bis `release` ohne Antwort. */
  async hold(url: RegExp): Promise<void> {
    await this.page.route(url, (route) => {
      this.held.push(route);
    });
  }

  get heldCount(): number {
    return this.held.length;
  }

  async release(): Promise<void> {
    for (const route of this.held.splice(0)) {
      await route.continue();
    }
  }

  async restore(): Promise<void> {
    await this.page.unrouteAll();
  }

  /** Erlaubt eine Fehlerantwort, die das Szenario herbeiführt, etwa „404 POST /api/attempts“. */
  allow(error: string): void {
    this.allowed.push(error);
  }
}

/** Was sich ein Szenario zwischen seinen Schritten merkt. */
class State {
  /** Die Lektion, um die es geht. */
  lesson = 'Üben';
  /** Der Satz, um den es geht. */
  sentence = '';
  /** Zahl der Sätze der Einheit. */
  count = 0;
  /** Das ins Feld eingefügte JSON. */
  json = '';
  /** Kacheln im Vorrat samt Lage, bevor eine angetippt wurde. */
  pool: { word: string; x: number; y: number }[] = [];
}

// Was Schritte mehrerer Dateien brauchen.

/** Sätze einer Tabelle mit „Deutsch“ und „Niederländisch“; „ / “ trennt mehrere Übersetzungen. */
export const sentencesOf = (table: DataTable): Record<string, string[]> =>
  Object.fromEntries(
    table.hashes().map((row) => [row['Deutsch'], row['Niederländisch'].split(' / ')]),
  );

export const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });

export const textField = (page: Page) => page.getByLabel('Auf Niederländisch');

/** Der Eintrag einer Lektion auf der Übersicht. */
export const lessonLink = (page: Page, title: string) =>
  page.getByRole('link').filter({ has: page.getByText(title, { exact: true }) });

export const test = base.extend<{ api: Api; network: Network; state: State }>({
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
  network: [
    async ({ page }, use) => {
      const network = new Network(page);
      await use(network);
      await network.release();
      expect(network.errors, 'Fehler auf der Seite').toEqual([]);
    },
    { auto: true },
  ],
  state: async ({}, use) => use(new State()),
});

export const { Given, When, Then } = createBdd(test);
